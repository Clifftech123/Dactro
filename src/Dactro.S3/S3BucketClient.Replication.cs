namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<ReplicationConfiguration?> GetReplicationAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketReplicationAsync(new GetBucketReplicationRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "ReplicationConfigurationNotFoundError").ConfigureAwait(false);
        return response?.Configuration is { Rules.Count: > 0 } configuration ? configuration : null;
    }

    /// <inheritdoc />
    public Task SetReplicationAsync(string bucketName, ReplicationConfiguration replication,
        string? objectLockToken = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(replication);
        if (string.IsNullOrWhiteSpace(replication.Role) || replication.Rules is not { Count: > 0 and <= 1_000 })
            throw new ArgumentException("A replication configuration needs an IAM role and 1 to 1,000 rules.",
                nameof(replication));
        return SendAsync(bucketName, () => _client.PutBucketReplicationAsync(new PutBucketReplicationRequest
        {
            BucketName = bucketName,
            Configuration = replication,
            Token = objectLockToken,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteReplicationAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteBucketReplicationAsync(new DeleteBucketReplicationRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);
}
