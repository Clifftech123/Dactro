namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<ServerSideEncryptionConfiguration?> GetEncryptionAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketEncryptionAsync(new GetBucketEncryptionRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "ServerSideEncryptionConfigurationNotFoundError")
            .ConfigureAwait(false);
        return response?.ServerSideEncryptionConfiguration;
    }

    /// <inheritdoc />
    public Task SetEncryptionAsync(string bucketName, ServerSideEncryptionConfiguration encryption,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(encryption);
        if (encryption.ServerSideEncryptionRules is not { Count: > 0 })
            throw new ArgumentException("An encryption configuration needs a rule.", nameof(encryption));
        return SendAsync(bucketName, () => _client.PutBucketEncryptionAsync(new PutBucketEncryptionRequest
        {
            BucketName = bucketName,
            ServerSideEncryptionConfiguration = encryption,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteEncryptionAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteBucketEncryptionAsync(new DeleteBucketEncryptionRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);
}
