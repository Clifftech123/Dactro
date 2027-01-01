namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<BucketDefaultStorageClass?> GetDefaultStorageClassAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName, () => _client.GetBucketDefaultStorageClassAsync(
            new GetBucketDefaultStorageClassRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return response.DefaultStorageClassConfiguration?.DefaultStorageClass;
    }

    /// <inheritdoc />
    public Task SetDefaultStorageClassAsync(string bucketName, BucketDefaultStorageClass storageClass,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(storageClass);
        return SendAsync(bucketName, () => _client.PutBucketDefaultStorageClassAsync(
            new PutBucketDefaultStorageClassRequest
            {
                BucketName = bucketName,
                DefaultStorageClassConfiguration = new DefaultStorageClassConfiguration
                {
                    DefaultStorageClass = storageClass,
                },
            }, cancellationToken), cancellationToken);
    }
}
