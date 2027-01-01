namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task UpdateEncryptionAsync(string bucketName, string key, string kmsKeyArn,
        bool bucketKeyEnabled = false, string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(kmsKeyArn);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UpdateObjectEncryptionRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            ObjectEncryption = new ObjectEncryption
            {
                SSEKMS = new SSEKMSEncryption { KMSKeyArn = kmsKeyArn, BucketKeyEnabled = bucketKeyEnabled },
            },
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.UpdateObjectEncryptionAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
