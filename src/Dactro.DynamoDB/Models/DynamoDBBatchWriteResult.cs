namespace Dactro.DynamoDB;

/// <summary>
/// What was left unwritten by <see cref="IDynamoDBItemClient.PutManyAsync"/> or
/// <see cref="IDynamoDBItemClient.DeleteManyAsync"/> after every retry.
/// </summary>
/// <param name="UnprocessedItems">
/// The items that were not put, or the keys that were not deleted, usually because the table's throughput was
/// exceeded. Empty when everything was written. Send them again later.
/// </param>
public sealed record DynamoDBBatchWriteResult(IReadOnlyList<Dictionary<string, AttributeValue>> UnprocessedItems);
