namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<PublicAccessBlockConfiguration?> GetPublicAccessBlockAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetPublicAccessBlockAsync(new GetPublicAccessBlockRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchPublicAccessBlockConfiguration").ConfigureAwait(false);
        return response?.PublicAccessBlockConfiguration;
    }

    /// <inheritdoc />
    public Task SetPublicAccessBlockAsync(string bucketName, PublicAccessBlockConfiguration publicAccessBlock,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(publicAccessBlock);
        return SendAsync(bucketName, () => _client.PutPublicAccessBlockAsync(new PutPublicAccessBlockRequest
        {
            BucketName = bucketName,
            PublicAccessBlockConfiguration = publicAccessBlock,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeletePublicAccessBlockAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeletePublicAccessBlockAsync(new DeletePublicAccessBlockRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);

    /// <inheritdoc />
    public async Task<ObjectOwnership?> GetObjectOwnershipAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketOwnershipControlsAsync(
                new GetBucketOwnershipControlsRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken, "OwnershipControlsNotFoundError").ConfigureAwait(false);
        return response?.OwnershipControls?.Rules?.FirstOrDefault()?.ObjectOwnership;
    }

    /// <inheritdoc />
    public Task SetObjectOwnershipAsync(string bucketName, ObjectOwnership objectOwnership,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(objectOwnership);
        return SendAsync(bucketName, () => _client.PutBucketOwnershipControlsAsync(
            new PutBucketOwnershipControlsRequest
            {
                BucketName = bucketName,
                OwnershipControls = new OwnershipControls
                {
                    Rules = [new OwnershipControlsRule { ObjectOwnership = objectOwnership }],
                },
            }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteObjectOwnershipAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName, () => _client.DeleteBucketOwnershipControlsAsync(
            new DeleteBucketOwnershipControlsRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken);

    /// <inheritdoc />
    public async Task<S3AccessControlList> GetAccessControlListAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await SendAsync(bucketName,
            () => _client.GetBucketAclAsync(new GetBucketAclRequest { BucketName = bucketName }, cancellationToken),
            cancellationToken).ConfigureAwait(false);
        return new S3AccessControlList { Owner = response.Owner, Grants = response.Grants ?? [] };
    }

    /// <inheritdoc />
    public Task SetAccessControlListAsync(string bucketName, S3CannedACL cannedAcl,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cannedAcl);
        return SendAsync(bucketName, () => _client.PutBucketAclAsync(new PutBucketAclRequest
        {
            BucketName = bucketName,
            ACL = cannedAcl,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task SetAccessControlListAsync(string bucketName, S3AccessControlList accessControlList,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(accessControlList);
        return SendAsync(bucketName, () => _client.PutBucketAclAsync(new PutBucketAclRequest
        {
            BucketName = bucketName,
            AccessControlPolicy = accessControlList,
        }, cancellationToken), cancellationToken);
    }
}
