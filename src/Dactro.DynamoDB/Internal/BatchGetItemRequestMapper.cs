namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="BatchGetItemRequest"/> for one table.
/// </summary>
internal static class BatchGetItemRequestMapper
{
    internal static BatchGetItemRequest ToBatchGetItemRequest(string tableName,
        List<Dictionary<string, AttributeValue>> keys, DynamoDBGetOptions? options) =>
        new()
        {
            RequestItems = new()
            {
                [tableName] = new KeysAndAttributes
                {
                    Keys = keys,
                    ConsistentRead = options?.ConsistentRead,
                    ProjectionExpression = options?.ProjectionExpression,
                    ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
                },
            },
        };
}
