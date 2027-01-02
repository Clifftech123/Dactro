namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="BatchWriteItemRequest"/> for one table.
/// </summary>
internal static class BatchWriteItemRequestMapper
{
    internal static BatchWriteItemRequest ToBatchWriteItemRequest(string tableName, List<WriteRequest> requests) =>
        new() { RequestItems = new() { [tableName] = requests } };
}
