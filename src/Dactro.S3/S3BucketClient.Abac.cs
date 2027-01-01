namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<bool> GetAbacAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketAbacAsync(new GetBucketAbacRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return response.AbacStatus?.Status == BucketAbacStatus.Enabled;
    }

    /// <inheritdoc />
    public Task SetAbacAsync(string bucketName, bool enabled, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName, () => _client.PutBucketAbacAsync(new PutBucketAbacRequest
        {
            BucketName = bucketName,
            AbacStatus = new AbacStatus { Status = enabled ? BucketAbacStatus.Enabled : BucketAbacStatus.Disabled },
        }, cancellationToken), cancellationToken);
}
