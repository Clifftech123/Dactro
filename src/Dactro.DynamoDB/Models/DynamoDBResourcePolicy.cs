namespace Dactro.DynamoDB;

/// <summary>
/// The resource-based policy of a table or stream, from <see cref="IDynamoDBTableClient.GetResourcePolicyAsync"/>.
/// </summary>
/// <param name="Policy">
/// The policy document, in JSON.
/// </param>
/// <param name="RevisionId">
/// The revision of the policy. Pass it when you change or delete the policy, so a change made in between is not lost.
/// </param>
public sealed record DynamoDBResourcePolicy(string Policy, string RevisionId);
