namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="ExecuteStatementRequest"/>.
/// </summary>
internal static class ExecuteStatementRequestMapper
{
    internal static ExecuteStatementRequest ToExecuteStatementRequest(string statement,
        IEnumerable<AttributeValue>? parameters, DynamoDBStatementOptions? options)
    {
        var values = parameters?.ToList();
        return new ExecuteStatementRequest
        {
            Statement = statement,
            // DynamoDB rejects an empty parameter list, so none is sent when there are no parameters.
            Parameters = values is { Count: > 0 } ? values : null,
            ConsistentRead = options?.ConsistentRead,
            Limit = options?.Limit,
            NextToken = options?.NextToken,
        };
    }
}
