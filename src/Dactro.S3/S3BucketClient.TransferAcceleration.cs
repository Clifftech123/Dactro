namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<bool> GetTransferAccelerationAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName, () => _client.GetBucketAccelerateConfigurationAsync(
            new GetBucketAccelerateConfigurationRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return response.Status == BucketAccelerateStatus.Enabled;
    }

    /// <inheritdoc />
    public Task SetTransferAccelerationAsync(string bucketName, bool enabled,
        CancellationToken cancellationToken = default) =>
        SendAsync(bucketName, () => _client.PutBucketAccelerateConfigurationAsync(
            new PutBucketAccelerateConfigurationRequest
            {
                BucketName = bucketName,
                AccelerateConfiguration = new AccelerateConfiguration
                {
                    Status = enabled ? BucketAccelerateStatus.Enabled : BucketAccelerateStatus.Suspended,
                },
            }, cancellationToken), cancellationToken);
}
