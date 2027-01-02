namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="SearchVectorsRequest"/>.
/// </summary>
internal static class SearchVectorsRequestMapper
{
    internal static SearchVectorsRequest ToSearchVectorsRequest(string tableName, string indexName,
        List<AttributeValue> searchVector, int topK, DynamoDBVectorSearchOptions? options) =>
        new()
        {
            TableName = tableName,
            IndexName = indexName,
            SearchVector = searchVector,
            TopK = topK,
            SearchConditionExpression = options?.SearchConditionExpression,
            ProjectionExpression = options?.ProjectionExpression,
            ExpressionAttributeNames = options?.ExpressionAttributeNames.NullIfEmpty(),
            ExpressionAttributeValues = options?.ExpressionAttributeValues.NullIfEmpty(),
        };
}
