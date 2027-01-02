namespace Dactro.DynamoDB;

/// <summary>
/// One page of a query, returned by <see cref="IDynamoDBItemClient.QueryPageAsync"/>.
/// </summary>
/// <param name="Items">
/// The items of this page. A page can be empty while more pages follow, when the filter left out every item read.
/// </param>
/// <param name="LastEvaluatedKey">
/// The key to continue from: pass it as <see cref="DynamoDBQueryOptions.ExclusiveStartKey"/> to get the next page.
/// It is <c>null</c> after the last page. It can be set even when no more items follow.
/// </param>
public sealed record DynamoDBQueryPage(IReadOnlyList<Dictionary<string, AttributeValue>> Items,
    Dictionary<string, AttributeValue>? LastEvaluatedKey);
