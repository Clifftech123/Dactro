namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="DeleteItemRequest"/>.
/// </summary>
internal static class DeleteItemRequestMapper
{
    internal static DeleteItemRequest ToDeleteItemRequest(string tableName, IDictionary<string, AttributeValue> key,
        DynamoDBWriteOptions? options) =>
        new()
        {
            TableName = tableName,
            Key = key.ToAttributeMap(),
            ConditionExpression = options?.ConditionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
            ReturnValues = options?.ReturnValues,
            ReturnValuesOnConditionCheckFailure = options?.ReturnValuesOnConditionCheckFailure,
        };
}
