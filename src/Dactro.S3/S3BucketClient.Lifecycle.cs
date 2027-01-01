namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<S3BucketLifecycle?> GetLifecycleAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        // The SDK returns an empty configuration for a bucket with no rules; older versions threw this error.
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetLifecycleConfigurationAsync(
                new GetLifecycleConfigurationRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken, "NoSuchLifecycleConfiguration").ConfigureAwait(false);
        return response?.Configuration is { Rules.Count: > 0 } configuration
            ? new S3BucketLifecycle(configuration.Rules)
            {
                TransitionDefaultMinimumObjectSize = response.TransitionDefaultMinimumObjectSize,
            }
            : null;
    }

    /// <inheritdoc />
    public Task SetLifecycleAsync(string bucketName, S3BucketLifecycle lifecycle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        if (lifecycle.Rules is not { Count: > 0 and <= 1_000 })
            throw new ArgumentException("A lifecycle configuration has 1 to 1,000 rules.", nameof(lifecycle));
        return SendAsync(bucketName, () => _client.PutLifecycleConfigurationAsync(
            new PutLifecycleConfigurationRequest
            {
                BucketName = bucketName,
                Configuration = new LifecycleConfiguration { Rules = [.. lifecycle.Rules] },
                TransitionDefaultMinimumObjectSize = lifecycle.TransitionDefaultMinimumObjectSize,
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteLifecycleAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName, () => _client.DeleteLifecycleConfigurationAsync(
            new DeleteLifecycleConfigurationRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken);
}
