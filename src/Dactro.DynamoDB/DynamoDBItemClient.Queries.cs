namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public IAsyncEnumerable<Dictionary<string, AttributeValue>> QueryAsync(string tableName,
        string keyConditionExpression, DynamoDBQueryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Checked here, not inside the iterator, so bad arguments fail at the call and not on first enumeration.
        CheckQuery(tableName, keyConditionExpression, options);
        return QueryPagesAsync(tableName, keyConditionExpression, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DynamoDBItemPage> QueryPageAsync(string tableName, string keyConditionExpression,
        DynamoDBQueryOptions? options = null, CancellationToken cancellationToken = default)
    {
        CheckQuery(tableName, keyConditionExpression, options);
        cancellationToken.ThrowIfCancellationRequested();

        var request = QueryRequestMapper.ToQueryRequest(tableName, keyConditionExpression, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.QueryAsync(request, cancellationToken))
            .ConfigureAwait(false);
        var next = response.LastEvaluatedKey is { Count: > 0 } key ? key : null;
        return new DynamoDBItemPage(response.Items ?? [], next, response.Count ?? 0,
            response.ScannedCount ?? 0);
    }

    private static void CheckQuery(string tableName, string keyConditionExpression, DynamoDBQueryOptions? options)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Expression(keyConditionExpression, nameof(keyConditionExpression));
        DynamoDBArgumentGuard.Limit(options?.Limit, nameof(options));
    }

    private async IAsyncEnumerable<Dictionary<string, AttributeValue>> QueryPagesAsync(string tableName,
        string keyConditionExpression, DynamoDBQueryOptions? options,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // A request of its own for each enumeration, so enumerating the result again starts from the beginning.
        var request = QueryRequestMapper.ToQueryRequest(tableName, keyConditionExpression, options);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await DynamoDBRequestExecutor
                .ExecuteAsync(() => _client.QueryAsync(request, cancellationToken))
                .ConfigureAwait(false);

            foreach (var item in page.Items ?? [])
                yield return item;

            // An empty LastEvaluatedKey marks the last page. A page can be empty and still have one, when the filter
            // left out every item it read, so the loop goes on by the key and not by the item count.
            if (page.LastEvaluatedKey is not { Count: > 0 })
                yield break;
            request.ExclusiveStartKey = page.LastEvaluatedKey;
        }
    }
}
