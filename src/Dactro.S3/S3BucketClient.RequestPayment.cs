namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<bool> GetRequesterPaysAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketRequestPaymentAsync(new GetBucketRequestPaymentRequest { BucketName = bucketName },
                cancellationToken), cancellationToken).ConfigureAwait(false);
        return string.Equals(response.Payer, "Requester", StringComparison.Ordinal);
    }

    /// <inheritdoc />
    public Task SetRequesterPaysAsync(string bucketName, bool enabled, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName, () => _client.PutBucketRequestPaymentAsync(new PutBucketRequestPaymentRequest
        {
            BucketName = bucketName,
            RequestPaymentConfiguration = new RequestPaymentConfiguration
            {
                Payer = enabled ? "Requester" : "BucketOwner",
            },
        }, cancellationToken), cancellationToken);
}
