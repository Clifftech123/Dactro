namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    // AWS answers a read of a legal hold or retention that was never set with this error code.
    private const string NoObjectLockSetting = "NoSuchObjectLockConfiguration";

    /// <inheritdoc />
    public async Task<bool> GetLegalHoldAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectLegalHoldRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        var response = await S3RequestExecutor
            .ExecuteOrDefaultAsync(() => _client.GetObjectLegalHoldAsync(request, cancellationToken),
                NoObjectLockSetting)
            .ConfigureAwait(false);
        return response?.LegalHold?.Status == ObjectLockLegalHoldStatus.On;
    }

    /// <inheritdoc />
    public async Task SetLegalHoldAsync(string bucketName, string key, bool enabled, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new PutObjectLegalHoldRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            LegalHold = new ObjectLockLegalHold
            {
                Status = enabled ? ObjectLockLegalHoldStatus.On : ObjectLockLegalHoldStatus.Off,
            },
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectLegalHoldAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<S3ObjectRetention?> GetRetentionAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectRetentionRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        var response = await S3RequestExecutor
            .ExecuteOrDefaultAsync(() => _client.GetObjectRetentionAsync(request, cancellationToken),
                NoObjectLockSetting)
            .ConfigureAwait(false);
        return S3ObjectRetentionMapper.ToS3ObjectRetention(response?.Retention);
    }

    /// <inheritdoc />
    public async Task SetRetentionAsync(string bucketName, string key, S3ObjectRetention retention,
        string? versionId = null, bool bypassGovernanceRetention = false,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        ArgumentNullException.ThrowIfNull(retention);
        ArgumentNullException.ThrowIfNull(retention.Mode, nameof(retention));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new PutObjectRetentionRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            BypassGovernanceRetention = bypassGovernanceRetention ? true : null,
            Retention = new ObjectLockRetention
            {
                Mode = retention.Mode,
                RetainUntilDate = retention.RetainUntil.UtcDateTime,
            },
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectRetentionAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
