namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3AccessControlList> GetAccessControlListAsync(string bucketName, string key,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectAclRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.GetObjectAclAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return new S3AccessControlList { Owner = response.Owner, Grants = response.Grants ?? [] };
    }

    /// <inheritdoc />
    public Task SetAccessControlListAsync(string bucketName, string key, S3CannedACL cannedAcl,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cannedAcl);
        return PutObjectAclAsync(new PutObjectAclRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            ACL = cannedAcl,
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task SetAccessControlListAsync(string bucketName, string key, S3AccessControlList accessControlList,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(accessControlList);
        return PutObjectAclAsync(new PutObjectAclRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            AccessControlPolicy = accessControlList,
        }, cancellationToken);
    }

    private async Task PutObjectAclAsync(PutObjectAclRequest request, CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(request.BucketName, "bucketName");
        S3ArgumentGuard.Key(request.Key, "key");
        cancellationToken.ThrowIfCancellationRequested();

        await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectAclAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
