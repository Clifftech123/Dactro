namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="QueryRequest"/>.
/// </summary>
internal static class QueryRequestMapper
{
    internal static QueryRequest ToQueryRequest(string tableName, string keyConditionExpression,
        DynamoDBQueryOptions? options) =>
        new()
        {
            TableName = tableName,
            KeyConditionExpression = keyConditionExpression,
            IndexName = options?.IndexName,
            FilterExpression = options?.FilterExpression,
            ProjectionExpression = options?.ProjectionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
            ScanIndexForward = options?.ScanIndexForward ?? true,
            ConsistentRead = options?.ConsistentRead,
            Limit = options?.Limit,
            ExclusiveStartKey = options?.ExclusiveStartKey.NullIfEmpty(),
            Select = options?.Select,
        };
}
