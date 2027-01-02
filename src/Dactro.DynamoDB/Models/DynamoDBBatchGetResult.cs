namespace Dactro.DynamoDB;

/// <summary>
/// The items <see cref="IDynamoDBItemClient.GetManyAsync"/> read, and the keys left unread after every retry.
/// </summary>
/// <param name="Items">
/// The items found, in no particular order. A key with no item adds nothing.
/// </param>
/// <param name="UnprocessedKeys">
/// The keys DynamoDB did not read, usually because the table's throughput was exceeded. Empty when every key was
/// read. Read them again later.
/// </param>
public sealed record DynamoDBBatchGetResult(IReadOnlyList<Dictionary<string, AttributeValue>> Items,
    IReadOnlyList<Dictionary<string, AttributeValue>> UnprocessedKeys);
