namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetItemRequest"/>.
/// </summary>
internal static class GetItemRequestMapper
{
    internal static GetItemRequest ToGetItemRequest(string tableName, IDictionary<string, AttributeValue> key,
        DynamoDBGetOptions? options) =>
        new()
        {
            TableName = tableName,
            Key = key.ToAttributeMap(),
            ConsistentRead = options?.ConsistentRead,
            ProjectionExpression = options?.ProjectionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
        };
}
