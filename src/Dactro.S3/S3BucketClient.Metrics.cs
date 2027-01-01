namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<MetricsConfiguration?> GetMetricsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        var response = await GetOrDefaultAsync(bucketName, () => _client.GetBucketMetricsConfigurationAsync(
            new GetBucketMetricsConfigurationRequest { BucketName = bucketName, MetricsId = id },
            cancellationToken), cancellationToken, NoSuchConfiguration).ConfigureAwait(false);
        return response?.MetricsConfiguration;
    }

    /// <inheritdoc />
    public Task SetMetricsConfigurationAsync(string bucketName, MetricsConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        S3ArgumentGuard.ConfigurationId(configuration.MetricsId, nameof(configuration));
        return SendAsync(bucketName, () => _client.PutBucketMetricsConfigurationAsync(
            new PutBucketMetricsConfigurationRequest
            {
                BucketName = bucketName,
                MetricsId = configuration.MetricsId,
                MetricsConfiguration = configuration,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteMetricsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        return DeleteConfigurationAsync(bucketName, () => _client.DeleteBucketMetricsConfigurationAsync(
            new DeleteBucketMetricsConfigurationRequest { BucketName = bucketName, MetricsId = id },
            cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<MetricsConfiguration> GetMetricsConfigurationsAsync(string bucketName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        var request = new ListBucketMetricsConfigurationsRequest { BucketName = bucketName };
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListBucketMetricsConfigurationsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var configuration in response.MetricsConfigurationList ?? [])
                yield return configuration;
            request.ContinuationToken = response.IsTruncated == true ? response.NextToken : null;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }
}
