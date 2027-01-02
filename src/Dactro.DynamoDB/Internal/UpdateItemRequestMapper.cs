namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="UpdateItemRequest"/>.
/// </summary>
internal static class UpdateItemRequestMapper
{
    internal static UpdateItemRequest ToUpdateItemRequest(string tableName, IDictionary<string, AttributeValue> key,
        string updateExpression, DynamoDBWriteOptions? options) =>
        new()
        {
            TableName = tableName,
            Key = key.ToAttributeMap(),
            UpdateExpression = updateExpression,
            ConditionExpression = options?.ConditionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
            // By default the item is returned as it is after the update, so a counter or a version needs no second
            // read.
            ReturnValues = options?.ReturnValues ?? ReturnValue.ALL_NEW,
            ReturnValuesOnConditionCheckFailure = options?.ReturnValuesOnConditionCheckFailure,
        };
}
