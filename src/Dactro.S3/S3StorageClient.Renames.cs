namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task RenameAsync(string bucketName, string sourceKey, string destinationKey,
        S3RenameOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(sourceKey, nameof(sourceKey));
        S3ArgumentGuard.Key(destinationKey, nameof(destinationKey));
        options ??= new S3RenameOptions();
        S3ArgumentGuard.Conditions(options.Overwrite, options.DestinationIfMatch, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new RenameObjectRequest
        {
            BucketName = bucketName,
            Key = destinationKey,
            RenameSource = sourceKey,
            SourceIfMatch = options.SourceIfMatch,
            DestinationIfMatch = options.DestinationIfMatch,
            // If-None-Match: * makes AWS refuse to rename onto an existing name.
            DestinationIfNoneMatch = options.Overwrite ? null : "*",
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.RenameObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
