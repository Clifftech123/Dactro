namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task RestoreAsync(string bucketName, string key, int days, S3RestoreOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        cancellationToken.ThrowIfCancellationRequested();

        var request = RestoreObjectRequestMapper.ToRestoreObjectRequest(bucketName, key, days, options);
        await S3RequestExecutor.ExecuteAsync(() => _client.RestoreObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
