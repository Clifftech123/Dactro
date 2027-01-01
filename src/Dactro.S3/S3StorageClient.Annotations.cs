namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task SetAnnotationAsync(string bucketName, string key, string name, byte[] content,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.AnnotationName(name);
        S3ArgumentGuard.AnnotationContent(content);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new PutObjectAnnotationRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            AnnotationName = name,
            AnnotationPayload = new MemoryStream(content, writable: false),
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectAnnotationAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<S3Annotation> GetAnnotationAsync(string bucketName, string key, string name,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.AnnotationName(name);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectAnnotationRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            AnnotationName = name,
        };
        using var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.GetObjectAnnotationAsync(request, cancellationToken))
            .ConfigureAwait(false);
        using var content = new MemoryStream();
        await response.ResponseStream.CopyToAsync(content, cancellationToken).ConfigureAwait(false);
        return new S3Annotation(name, content.ToArray())
        {
            ETag = response.ETag,
            LastModified = response.LastModified.ToUtcDateTimeOffset(),
            ObjectVersionId = response.ObjectVersionId,
        };
    }

    /// <inheritdoc />
    public async Task DeleteAnnotationAsync(string bucketName, string key, string name, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.AnnotationName(name);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new DeleteObjectAnnotationRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            AnnotationName = name,
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.DeleteObjectAnnotationAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<S3AnnotationDetails> GetAnnotationsAsync(string bucketName, string key,
        string? prefix = null, string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        return GetAnnotationPagesAsync(bucketName, key, prefix, versionId, cancellationToken);
    }

    private async IAsyncEnumerable<S3AnnotationDetails> GetAnnotationPagesAsync(string bucketName, string key,
        string? prefix, string? versionId, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = new ListObjectAnnotationsRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            AnnotationPrefix = prefix,
        };
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListObjectAnnotationsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var entry in page.Annotations ?? [])
                yield return new S3AnnotationDetails(entry.AnnotationName, entry.Size ?? 0, entry.ETag,
                    entry.LastModified.ToUtcDateTimeOffset());
            if (string.IsNullOrEmpty(page.NextContinuationToken))
                yield break;
            request.ContinuationToken = page.NextContinuationToken;
        }
    }
}
