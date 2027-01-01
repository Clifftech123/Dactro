namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<IntelligentTieringConfiguration?> GetIntelligentTieringConfigurationAsync(string bucketName,
        string id, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketIntelligentTieringConfigurationAsync(
                new GetBucketIntelligentTieringConfigurationRequest
                {
                    BucketName = bucketName,
                    IntelligentTieringId = id,
                }, cancellationToken), cancellationToken, NoSuchConfiguration).ConfigureAwait(false);
        return response?.IntelligentTieringConfiguration;
    }

    /// <inheritdoc />
    public Task SetIntelligentTieringConfigurationAsync(string bucketName,
        IntelligentTieringConfiguration configuration, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        S3ArgumentGuard.ConfigurationId(configuration.IntelligentTieringId, nameof(configuration));
        return SendAsync(bucketName, () => _client.PutBucketIntelligentTieringConfigurationAsync(
            new PutBucketIntelligentTieringConfigurationRequest
            {
                BucketName = bucketName,
                IntelligentTieringId = configuration.IntelligentTieringId,
                IntelligentTieringConfiguration = configuration,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteIntelligentTieringConfigurationAsync(string bucketName, string id,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.ConfigurationId(id, nameof(id));
        return DeleteConfigurationAsync(bucketName, () => _client.DeleteBucketIntelligentTieringConfigurationAsync(
            new DeleteBucketIntelligentTieringConfigurationRequest
            {
                BucketName = bucketName,
                IntelligentTieringId = id,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public async IAsyncEnumerable<IntelligentTieringConfiguration> GetIntelligentTieringConfigurationsAsync(
        string bucketName, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        var request = new ListBucketIntelligentTieringConfigurationsRequest { BucketName = bucketName };
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListBucketIntelligentTieringConfigurationsAsync(request,
                    cancellationToken))
                .ConfigureAwait(false);
            foreach (var configuration in response.IntelligentTieringConfigurationList ?? [])
                yield return configuration;
            request.ContinuationToken = response.IsTruncated == true ? response.NextContinuationToken : null;
        }
        while (!string.IsNullOrEmpty(request.ContinuationToken));
    }
}
