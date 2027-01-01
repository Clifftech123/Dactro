namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<S3BucketVersioningConfig> GetVersioningAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketVersioningAsync(new GetBucketVersioningRequest { BucketName = bucketName },
                cancellationToken), cancellationToken).ConfigureAwait(false);
        return response.VersioningConfig ?? new S3BucketVersioningConfig { Status = VersionStatus.Off };
    }

    /// <inheritdoc />
    public Task SetVersioningAsync(string bucketName, S3BucketVersioningConfig versioning, MfaCodes? mfaCodes = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(versioning);
        if (versioning.Status != VersionStatus.Enabled && versioning.Status != VersionStatus.Suspended)
            throw new ArgumentException("Versioning can be set to Enabled or Suspended; once on it cannot be off.",
                nameof(versioning));
        return SendAsync(bucketName, () => _client.PutBucketVersioningAsync(new PutBucketVersioningRequest
        {
            BucketName = bucketName,
            VersioningConfig = versioning,
            MfaCodes = mfaCodes,
        }, cancellationToken), cancellationToken);
    }
}
