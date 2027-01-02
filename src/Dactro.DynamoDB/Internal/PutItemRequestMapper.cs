namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="PutItemRequest"/>.
/// </summary>
internal static class PutItemRequestMapper
{
    internal static PutItemRequest ToPutItemRequest(string tableName, IDictionary<string, AttributeValue> item,
        DynamoDBWriteOptions? options) =>
        new()
        {
            TableName = tableName,
            Item = item.ToAttributeMap(),
            ConditionExpression = options?.ConditionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
            ReturnValues = options?.ReturnValues,
            ReturnValuesOnConditionCheckFailure = options?.ReturnValuesOnConditionCheckFailure,
        };
}
