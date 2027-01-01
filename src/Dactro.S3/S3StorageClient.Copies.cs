namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3CopyResult> CopyAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new S3CopyOptions();
        GuardCopy(sourceBucketName, sourceKey, destinationBucketName, destinationKey, options);

        var source = await HeadAsync(sourceBucketName, sourceKey, options.SourceVersionId, cancellationToken)
            .ConfigureAwait(false);
        return await CopyFromAsync(source, sourceBucketName, sourceKey, destinationBucketName, destinationKey, options,
            cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<S3CopyResult> MoveAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new S3CopyOptions();
        GuardCopy(sourceBucketName, sourceKey, destinationBucketName, destinationKey, options);
        // Copying onto the same key and then deleting the source would delete the only copy. Keys are case-sensitive.
        if (string.Equals(sourceBucketName, destinationBucketName, StringComparison.Ordinal)
            && string.Equals(sourceKey, destinationKey, StringComparison.Ordinal))
            throw new ArgumentException(
                "The destination is the source object. Use SetMetadataAsync to change an object in place.",
                nameof(destinationKey));

        // AWS moves an object by copying it and deleting the original. The source's ETag ties the copy and the
        // delete to the same content, so a write in between makes the move fail instead of deleting new data.
        var source = await HeadAsync(sourceBucketName, sourceKey, options.SourceVersionId, cancellationToken)
            .ConfigureAwait(false);
        options.SourceIfMatch ??= source.ETag;

        var copy = await CopyFromAsync(source, sourceBucketName, sourceKey, destinationBucketName, destinationKey,
            options, cancellationToken).ConfigureAwait(false);

        // A version ID already names exact content, and AWS takes no ETag condition with it.
        var ifMatch = options.SourceVersionId is null ? options.SourceIfMatch : null;
        var delete = DeleteObjectRequestMapper.ToDeleteObjectRequest(sourceBucketName, sourceKey,
            options.SourceVersionId, ifMatch);
        await S3RequestExecutor.ExecuteAsync(() => _client.DeleteObjectAsync(delete, cancellationToken))
            .ConfigureAwait(false);
        return copy;
    }

    /// <inheritdoc />
    public async Task<S3CopyResult> SetMetadataAsync(string bucketName, string key,
        IDictionary<string, string> metadata, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var current = await HeadAsync(bucketName, key, null, cancellationToken).ConfigureAwait(false);
        if (current.ContentLength <= S3TransferOptions.MaximumPartSize)
        {
            var request = CopyObjectRequestMapper.ToMetadataCopyRequest(bucketName, key, current, metadata);
            return await SendCopyAsync(request, cancellationToken).ConfigureAwait(false);
        }

        // One CopyObject takes up to 5 GiB, so a larger object is copied onto itself in parts, keeping its content
        // headers, storage class, encryption and tags.
        var tags = await GetSourceTagsAsync(current, bucketName, key, null, cancellationToken).ConfigureAwait(false);
        var initiate = InitiateMultipartUploadRequestMapper.ToCopyInitiateMultipartUploadRequest(bucketName, key,
            current, new Dictionary<string, string>(), null, tags, current.StorageClass,
            current.ServerSideEncryptionMethod, current.ServerSideEncryptionKeyManagementServiceKeyId);
        initiate.Metadata.Clear();
        initiate.Metadata.AddRange(metadata);
        var copyOptions = new S3CopyOptions();
        return await CopyInPartsAsync(current, current.ETag, bucketName, key, null, initiate, copyOptions.Transfer,
            overwrite: true, cancellationToken).ConfigureAwait(false);
    }

    private async Task<S3CopyResult> CopyFromAsync(GetObjectMetadataResponse source, string sourceBucketName,
        string sourceKey, string destinationBucketName, string destinationKey, S3CopyOptions options,
        CancellationToken cancellationToken)
    {
        if (source.ContentLength <= options.Transfer.MultipartThreshold)
        {
            var request = CopyObjectRequestMapper.ToCopyObjectRequest(sourceBucketName, sourceKey,
                destinationBucketName, destinationKey, options);
            return await SendCopyAsync(request, cancellationToken).ConfigureAwait(false);
        }

        var tags = options.Tags.Count > 0
            ? options.Tags
            : await GetSourceTagsAsync(source, sourceBucketName, sourceKey, options.SourceVersionId,
                cancellationToken).ConfigureAwait(false);
        var initiate = InitiateMultipartUploadRequestMapper.ToCopyInitiateMultipartUploadRequest(destinationBucketName,
            destinationKey, source, options.Metadata, options.ContentType, tags, options.StorageClass,
            options.ServerSideEncryption, options.KmsKeyId);
        // A SourceIfMatch the source no longer has fails the first part with 412, as it fails a single copy.
        return await CopyInPartsAsync(source, options.SourceIfMatch ?? source.ETag, sourceBucketName, sourceKey,
            options.SourceVersionId, initiate, options.Transfer, options.Overwrite, cancellationToken)
            .ConfigureAwait(false);
    }

    // Copies a source larger than one CopyObject takes, part by part inside AWS. Every part is tied to the source's
    // ETag, so a source that changes during the copy fails it, and a failed copy is aborted so no parts are left.
    private async Task<S3CopyResult> CopyInPartsAsync(GetObjectMetadataResponse source, string sourceETag,
        string sourceBucketName,
        string sourceKey, string? sourceVersionId, InitiateMultipartUploadRequest initiate,
        S3TransferOptions transfer, bool overwrite, CancellationToken cancellationToken)
    {
        var started = await S3RequestExecutor
            .ExecuteAsync(() => _client.InitiateMultipartUploadAsync(initiate, cancellationToken))
            .ConfigureAwait(false);
        var upload = new S3MultipartUpload(initiate.BucketName, initiate.Key, started.UploadId);
        try
        {
            var size = source.ContentLength;
            var partSize = Math.Max(transfer.PartSize,
                (size + S3ArgumentGuard.MaxParts - 1) / S3ArgumentGuard.MaxParts);
            var count = (int)((size + partSize - 1) / partSize);
            var parts = new S3UploadedPart[count];
            await Parallel.ForEachAsync(Enumerable.Range(1, count),
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = transfer.MaximumConcurrency,
                    CancellationToken = cancellationToken,
                },
                async (number, token) =>
                {
                    var start = (number - 1) * partSize;
                    var options = new S3CopyPartOptions
                    {
                        Range = new S3ByteRange(start, Math.Min(start + partSize, size) - 1),
                        SourceVersionId = sourceVersionId,
                        SourceIfMatch = sourceETag,
                    };
                    parts[number - 1] = await CopyPartAsync(upload, number, sourceBucketName, sourceKey, options,
                        token).ConfigureAwait(false);
                }).ConfigureAwait(false);

            var complete = CompleteMultipartUploadRequestMapper.ToCompleteMultipartUploadRequest(upload, parts,
                new S3CompleteMultipartUploadOptions { Overwrite = overwrite });
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.CompleteMultipartUploadAsync(complete, cancellationToken))
                .ConfigureAwait(false);
            return S3CopyResultMapper.ToS3CopyResult(response, source.VersionId);
        }
        catch
        {
            // The caller's token may be cancelled already; the abort must still run.
            await AbortMultipartUploadAsync(upload, CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    private async Task<IDictionary<string, string>> GetSourceTagsAsync(GetObjectMetadataResponse source,
        string bucketName, string key, string? versionId, CancellationToken cancellationToken)
    {
        if (source.TagsCount is not > 0)
            return new Dictionary<string, string>();
        var request = new GetObjectTaggingRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.GetObjectTaggingAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return (response.Tagging ?? []).ToDictionary(tag => tag.Key, tag => tag.Value);
    }

    private static void GuardCopy(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions options)
    {
        S3ArgumentGuard.BucketName(sourceBucketName, nameof(sourceBucketName));
        S3ArgumentGuard.Key(sourceKey, nameof(sourceKey));
        S3ArgumentGuard.BucketName(destinationBucketName, nameof(destinationBucketName));
        S3ArgumentGuard.Key(destinationKey, nameof(destinationKey));
        S3ArgumentGuard.Tags(options.Tags, nameof(options));
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
    }

    private async Task<S3CopyResult> SendCopyAsync(CopyObjectRequest request, CancellationToken cancellationToken)
    {
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.CopyObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3CopyResultMapper.ToS3CopyResult(response);
    }
}
