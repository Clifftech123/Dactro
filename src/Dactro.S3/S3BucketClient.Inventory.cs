namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<InventoryConfiguration?> GetInventoryConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        var response = await GetOrDefaultAsync(bucketName, () => _client.GetBucketInventoryConfigurationAsync(
            new GetBucketInventoryConfigurationRequest { BucketName = bucketName, InventoryId = id },
            cancellationToken), cancellationToken, NoSuchConfiguration).ConfigureAwait(false);
        return response?.InventoryConfiguration;
    }

    /// <inheritdoc />
    public Task SetInventoryConfigurationAsync(string bucketName, InventoryConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        S3ArgumentGuard.ConfigurationId(configuration.InventoryId, nameof(configuration));
        return SendAsync(bucketName, () => _client.PutBucketInventoryConfigurationAsync(
            new PutBucketInventoryConfigurationRequest
            {
                BucketName = bucketName,
                InventoryId = configuration.InventoryId,
                InventoryConfiguration = configuration,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteInventoryConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        return DeleteConfigurationAsync(bucketName, () => _client.DeleteBucketInventoryConfigurationAsync(
            new DeleteBucketInventoryConfigurationRequest { BucketName = bucketName, InventoryId = id },
            cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<InventoryConfiguration> GetInventoryConfigurationsAsync(string bucketName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        var request = new ListBucketInventoryConfigurationsRequest { BucketName = bucketName };
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListBucketInventoryConfigurationsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var configuration in response.InventoryConfigurationList ?? [])
                yield return configuration;
            request.ContinuationToken = response.IsTruncated == true ? response.NextToken : null;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }
}
