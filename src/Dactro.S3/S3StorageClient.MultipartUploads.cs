using Amazon.Runtime;

namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3MultipartUpload> StartMultipartUploadAsync(string bucketName, string key,
        S3MultipartUploadOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        options ??= new S3MultipartUploadOptions();
        S3ArgumentGuard.Tags(options.Tags, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = InitiateMultipartUploadRequestMapper.ToInitiateMultipartUploadRequest(bucketName, key, options);
        var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.InitiateMultipartUploadAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3MultipartUploadMapper.ToS3MultipartUpload(bucketName, key, response, options.ChecksumAlgorithm);
    }

    /// <inheritdoc />
    public async Task<S3UploadedPart> UploadPartAsync(S3MultipartUpload upload, int partNumber, Stream content,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        S3ArgumentGuard.PartNumber(partNumber);
        S3ArgumentGuard.Part(content);
        cancellationToken.ThrowIfCancellationRequested();

        var request = UploadPartRequestMapper.ToUploadPartRequest(upload, partNumber, content);
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.UploadPartAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3UploadedPartMapper.ToS3UploadedPart(partNumber, response);
    }

    /// <inheritdoc />
    public async Task<S3UploadedPart> CopyPartAsync(S3MultipartUpload upload, int partNumber,
        string sourceBucketName, string sourceKey, S3CopyPartOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        S3ArgumentGuard.PartNumber(partNumber);
        S3ArgumentGuard.BucketName(sourceBucketName, nameof(sourceBucketName));
        S3ArgumentGuard.Key(sourceKey, nameof(sourceKey));
        if (options?.Range is { } range)
            S3ArgumentGuard.Range(range, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = CopyPartRequestMapper.ToCopyPartRequest(upload, partNumber, sourceBucketName, sourceKey,
            options);
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.CopyPartAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3UploadedPartMapper.ToS3UploadedPart(partNumber, response);
    }

    /// <inheritdoc />
    public async Task<S3UploadResult> CompleteMultipartUploadAsync(S3MultipartUpload upload,
        IEnumerable<S3UploadedPart> parts, S3CompleteMultipartUploadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        ArgumentNullException.ThrowIfNull(parts);
        var all = parts.ToList();
        S3ArgumentGuard.UploadedParts(all);
        if (options is not null)
            S3ArgumentGuard.Conditions(options.Overwrite, options.IfMatch, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = CompleteMultipartUploadRequestMapper.ToCompleteMultipartUploadRequest(upload, all, options);
        var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.CompleteMultipartUploadAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3UploadResultMapper.ToS3UploadResult(response);
    }

    /// <inheritdoc />
    public async Task AbortMultipartUploadAsync(S3MultipartUpload upload,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new AbortMultipartUploadRequest
        {
            BucketName = upload.BucketName,
            Key = upload.Key,
            UploadId = upload.UploadId,
        };
        try
        {
            await _client.AbortMultipartUploadAsync(request, cancellationToken).ConfigureAwait(false);
        }
        // An upload that is already completed or aborted has nothing left to abort.
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound
            && error.ErrorCode == "NoSuchUpload")
        {
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }

    /// <inheritdoc />
    public IAsyncEnumerable<S3PartDetails> GetPartsAsync(S3MultipartUpload upload,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        return GetPartPagesAsync(upload, cancellationToken);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<S3MultipartUpload> GetMultipartUploadsAsync(string bucketName, string? prefix = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        return GetMultipartUploadPagesAsync(bucketName, prefix, cancellationToken);
    }

    /// <inheritdoc />
    public Task<Uri> GenerateUploadPartUrlAsync(S3MultipartUpload upload, int partNumber, TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.MultipartUpload(upload);
        S3ArgumentGuard.PartNumber(partNumber);
        S3ArgumentGuard.ExpiresIn(expiresIn);
        cancellationToken.ThrowIfCancellationRequested();

        return SignAsync(GetPreSignedUrlRequestMapper.ToGetPreSignedUrlRequest(upload, partNumber, expiresIn));
    }

    private async IAsyncEnumerable<S3PartDetails> GetPartPagesAsync(S3MultipartUpload upload,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = new ListPartsRequest
        {
            BucketName = upload.BucketName,
            Key = upload.Key,
            UploadId = upload.UploadId,
        };
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await S3RequestExecutor.ExecuteAsync(() => _client.ListPartsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var part in page.Parts ?? [])
                yield return S3PartDetailsMapper.ToS3PartDetails(part);
            if (page.IsTruncated != true || page.NextPartNumberMarker is not { } next)
                yield break;
            request.PartNumberMarker = next.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    private async IAsyncEnumerable<S3MultipartUpload> GetMultipartUploadPagesAsync(string bucketName,
        string? prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = new ListMultipartUploadsRequest { BucketName = bucketName, Prefix = prefix };
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListMultipartUploadsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var upload in page.MultipartUploads ?? [])
                yield return S3MultipartUploadMapper.ToS3MultipartUpload(bucketName, upload);
            if (page.IsTruncated != true)
                yield break;
            request.KeyMarker = page.NextKeyMarker;
            request.UploadIdMarker = page.NextUploadIdMarker;
        }
    }
}
