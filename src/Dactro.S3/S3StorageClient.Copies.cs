namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public Task<S3CopyResult> CopyAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(sourceBucketName, nameof(sourceBucketName));
        S3ArgumentGuard.Key(sourceKey, nameof(sourceKey));
        S3ArgumentGuard.BucketName(destinationBucketName, nameof(destinationBucketName));
        S3ArgumentGuard.Key(destinationKey, nameof(destinationKey));
        options ??= new S3CopyOptions();
        S3ArgumentGuard.Tags(options.Tags, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = CopyObjectRequestMapper.ToCopyObjectRequest(sourceBucketName, sourceKey, destinationBucketName,
            destinationKey, options);
        return SendCopyAsync(request, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<S3CopyResult> MoveAsync(string sourceBucketName, string sourceKey, string destinationBucketName,
        string destinationKey, S3CopyOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= new S3CopyOptions();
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

        var copy = await CopyAsync(sourceBucketName, sourceKey, destinationBucketName, destinationKey, options,
            cancellationToken).ConfigureAwait(false);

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
        var request = CopyObjectRequestMapper.ToMetadataCopyRequest(bucketName, key, current, metadata);
        return await SendCopyAsync(request, cancellationToken).ConfigureAwait(false);
    }

    private async Task<S3CopyResult> SendCopyAsync(CopyObjectRequest request, CancellationToken cancellationToken)
    {
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.CopyObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3CopyResultMapper.ToS3CopyResult(response);
    }
}
