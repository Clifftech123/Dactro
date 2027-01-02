namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<DynamoDBResourcePolicy?> GetResourcePolicyAsync(string resourceArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            // DynamoDB answers a table or stream with no policy with PolicyNotFoundException.
            .ExecuteOrDefaultAsync(() => _client.GetResourcePolicyAsync(
                    new GetResourcePolicyRequest { ResourceArn = resourceArn }, cancellationToken),
                DynamoDBErrorCodes.PolicyNotFound)
            .ConfigureAwait(false);
        // A table with no policy is answered with an error, but an empty policy also means there is none.
        return string.IsNullOrEmpty(response?.Policy)
            ? null
            : new DynamoDBResourcePolicy(response.Policy, response.RevisionId);
    }

    /// <inheritdoc />
    public async Task<string> SetResourcePolicyAsync(string resourceArn, string policy,
        string? expectedRevisionId = null, bool confirmRemoveSelfResourceAccess = false,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new PutResourcePolicyRequest
        {
            ResourceArn = resourceArn,
            Policy = policy,
            ExpectedRevisionId = expectedRevisionId,
            ConfirmRemoveSelfResourceAccess = confirmRemoveSelfResourceAccess,
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.PutResourcePolicyAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.RevisionId;
    }

    /// <inheritdoc />
    public async Task DeleteResourcePolicyAsync(string resourceArn, string? expectedRevisionId = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(resourceArn);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new DeleteResourcePolicyRequest
        {
            ResourceArn = resourceArn,
            ExpectedRevisionId = expectedRevisionId,
        };
        // Delete promises nothing happens when there is no policy. With a revision, DynamoDB answers a mismatch with
        // the same PolicyNotFoundException, so then it is thrown: the check the caller asked for must not look like
        // success.
        if (expectedRevisionId is null)
            await DynamoDBRequestExecutor
                .ExecuteOrDefaultAsync(() => _client.DeleteResourcePolicyAsync(request, cancellationToken),
                    DynamoDBErrorCodes.PolicyNotFound)
                .ConfigureAwait(false);
        else
            await DynamoDBRequestExecutor
                .ExecuteAsync(() => _client.DeleteResourcePolicyAsync(request, cancellationToken))
                .ConfigureAwait(false);
    }
}
