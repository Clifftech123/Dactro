namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<AnalyticsConfiguration?> GetAnalyticsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        var response = await GetOrDefaultAsync(bucketName, () => _client.GetBucketAnalyticsConfigurationAsync(
            new GetBucketAnalyticsConfigurationRequest { BucketName = bucketName, AnalyticsId = id },
            cancellationToken), cancellationToken, NoSuchConfiguration).ConfigureAwait(false);
        return response?.AnalyticsConfiguration;
    }

    /// <inheritdoc />
    public Task SetAnalyticsConfigurationAsync(string bucketName, AnalyticsConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        S3ArgumentGuard.ConfigurationId(configuration.AnalyticsId, nameof(configuration));
        return SendAsync(bucketName, () => _client.PutBucketAnalyticsConfigurationAsync(
            new PutBucketAnalyticsConfigurationRequest
            {
                BucketName = bucketName,
                AnalyticsId = configuration.AnalyticsId,
                AnalyticsConfiguration = configuration,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteAnalyticsConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        return DeleteConfigurationAsync(bucketName, () => _client.DeleteBucketAnalyticsConfigurationAsync(
            new DeleteBucketAnalyticsConfigurationRequest { BucketName = bucketName, AnalyticsId = id },
            cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<AnalyticsConfiguration> GetAnalyticsConfigurationsAsync(string bucketName,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        var request = new ListBucketAnalyticsConfigurationsRequest { BucketName = bucketName };
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListBucketAnalyticsConfigurationsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var configuration in response.AnalyticsConfigurationList ?? [])
                yield return configuration;
            request.ContinuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }
}
