namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<string?> GetPolicyAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketPolicyAsync(new GetBucketPolicyRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchBucketPolicy").ConfigureAwait(false);
        return response?.ToPolicy();
    }

    /// <inheritdoc />
    public Task SetPolicyAsync(string bucketName, string policy, bool confirmRemoveSelfBucketAccess = false,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketPolicy(policy);
        return SendAsync(bucketName, () => _client.PutBucketPolicyAsync(new PutBucketPolicyRequest
        {
            BucketName = bucketName,
            Policy = policy,
            ConfirmRemoveSelfBucketAccess = confirmRemoveSelfBucketAccess ? true : null,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeletePolicyAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteBucketPolicyAsync(new DeleteBucketPolicyRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);

    /// <inheritdoc />
    public async Task<bool> IsPolicyPublicAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketPolicyStatusAsync(new GetBucketPolicyStatusRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchBucketPolicy").ConfigureAwait(false);
        return response?.PolicyStatus?.IsPublic ?? false;
    }
}
