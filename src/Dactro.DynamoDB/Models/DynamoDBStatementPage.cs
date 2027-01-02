namespace Dactro.DynamoDB;

/// <summary>
/// What a PartiQL statement returned, from <see cref="IDynamoDBItemClient.ExecuteStatementAsync"/>.
/// </summary>
/// <param name="Items">
/// The items a <c>SELECT</c> read on this page. Empty for <c>INSERT</c>, <c>UPDATE</c> and <c>DELETE</c>.
/// </param>
/// <param name="NextToken">
/// The token to continue from: pass it as <see cref="DynamoDBStatementOptions.NextToken"/> with the same statement
/// to get the next page. It is <c>null</c> after the last page.
/// </param>
public sealed record DynamoDBStatementPage(IReadOnlyList<Dictionary<string, AttributeValue>> Items, string? NextToken);
