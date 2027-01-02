namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="ScanRequest"/>.
/// </summary>
internal static class ScanRequestMapper
{
    internal static ScanRequest ToScanRequest(string tableName, DynamoDBScanOptions? options) =>
        new()
        {
            TableName = tableName,
            IndexName = options?.IndexName,
            FilterExpression = options?.FilterExpression,
            ProjectionExpression = options?.ProjectionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
            ConsistentRead = options?.ConsistentRead,
            Limit = options?.Limit,
            ExclusiveStartKey = options?.ExclusiveStartKey.NullIfEmpty(),
            Select = options?.Select,
            Segment = options?.Segment,
            TotalSegments = options?.TotalSegments,
        };
}
