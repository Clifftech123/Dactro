namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<ObjectLockConfiguration?> GetObjectLockAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName, () => _client.GetObjectLockConfigurationAsync(
            new GetObjectLockConfigurationRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken, "ObjectLockConfigurationNotFoundError").ConfigureAwait(false);
        return response?.ObjectLockConfiguration;
    }

    /// <inheritdoc />
    public Task SetObjectLockAsync(string bucketName, ObjectLockConfiguration objectLock,
        string? objectLockToken = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(objectLock);
        return SendAsync(bucketName, () => _client.PutObjectLockConfigurationAsync(
            new PutObjectLockConfigurationRequest
            {
                BucketName = bucketName,
                ObjectLockConfiguration = objectLock,
                Token = objectLockToken,
            }, cancellationToken), cancellationToken);
    }
}
