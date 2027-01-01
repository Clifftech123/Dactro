namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<S3BucketLoggingConfig?> GetLoggingAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketLoggingAsync(new GetBucketLoggingRequest { BucketName = bucketName },
                cancellationToken), cancellationToken).ConfigureAwait(false);
        return string.IsNullOrEmpty(response.BucketLoggingConfig?.TargetBucketName)
            ? null
            : response.BucketLoggingConfig;
    }

    /// <inheritdoc />
    public Task SetLoggingAsync(string bucketName, S3BucketLoggingConfig logging,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(logging);
        if (string.IsNullOrWhiteSpace(logging.TargetBucketName))
            throw new ArgumentException("Logging needs a target bucket.", nameof(logging));
        return PutLoggingAsync(bucketName, logging, cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteLoggingAsync(string bucketName, CancellationToken cancellationToken = default) =>
        // Logging has no delete operation: an empty configuration turns it off.
        PutLoggingAsync(bucketName, new S3BucketLoggingConfig(), cancellationToken);

    private Task PutLoggingAsync(string bucketName, S3BucketLoggingConfig logging,
        CancellationToken cancellationToken) =>
        SendAsync(bucketName, () => _client.PutBucketLoggingAsync(new PutBucketLoggingRequest
        {
            BucketName = bucketName,
            LoggingConfig = logging,
        }, cancellationToken), cancellationToken);
}
