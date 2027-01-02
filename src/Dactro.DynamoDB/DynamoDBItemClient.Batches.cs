namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public Task<DynamoDBBatchWriteResult> PutManyAsync(string tableName,
        IEnumerable<IDictionary<string, AttributeValue>> items, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        ArgumentNullException.ThrowIfNull(items);
        var requests = items.Select(item =>
        {
            DynamoDBArgumentGuard.Item(item, nameof(items));
            return WriteRequestMapper.ToPutWriteRequest(item);
        }).ToList();
        return WriteManyAsync(tableName, requests, cancellationToken);
    }

    /// <inheritdoc />
    public Task<DynamoDBBatchWriteResult> DeleteManyAsync(string tableName,
        IEnumerable<IDictionary<string, AttributeValue>> keys, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        ArgumentNullException.ThrowIfNull(keys);
        var requests = keys.Select(key =>
        {
            DynamoDBArgumentGuard.Key(key, nameof(keys));
            return WriteRequestMapper.ToDeleteWriteRequest(key);
        }).ToList();
        return WriteManyAsync(tableName, requests, cancellationToken);
    }

    private async Task<DynamoDBBatchWriteResult> WriteManyAsync(string tableName, List<WriteRequest> requests,
        CancellationToken cancellationToken)
    {
        var retries = UnprocessedRetry.GetRetries(_client);
        var unprocessed = new List<Dictionary<string, AttributeValue>>();

        foreach (var batch in requests.Chunk(DynamoDBArgumentGuard.MaxRequestsPerBatchWrite))
        {
            var left = await UnprocessedRetry.SendAsync([.. batch], async pending =>
            {
                var request = BatchWriteItemRequestMapper.ToBatchWriteItemRequest(tableName, pending);
                var response = await DynamoDBRequestExecutor
                    .ExecuteAsync(() => _client.BatchWriteItemAsync(request, cancellationToken))
                    .ConfigureAwait(false);
                // UnprocessedItems has the same form as the request, so what is left can be sent as it is.
                return response.UnprocessedItems?.Values.SelectMany(requests => requests).ToList() ?? [];
            }, retries, _timeProvider, cancellationToken).ConfigureAwait(false);
            unprocessed.AddRange(left.Select(request => request.GetItemOrKey()));
        }

        return new DynamoDBBatchWriteResult(unprocessed);
    }

    /// <inheritdoc />
    public async Task<DynamoDBBatchGetResult> GetManyAsync(string tableName,
        IEnumerable<IDictionary<string, AttributeValue>> keys, DynamoDBGetOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        ArgumentNullException.ThrowIfNull(keys);
        var all = keys.Select(key =>
        {
            DynamoDBArgumentGuard.Key(key, nameof(keys));
            return key.ToAttributeMap();
        }).ToList();

        var retries = UnprocessedRetry.GetRetries(_client);
        var items = new List<Dictionary<string, AttributeValue>>();
        var unprocessed = new List<Dictionary<string, AttributeValue>>();
        foreach (var batch in all.Chunk(DynamoDBArgumentGuard.MaxKeysPerBatchGet))
        {
            var left = await UnprocessedRetry.SendAsync([.. batch], async pending =>
            {
                var request = BatchGetItemRequestMapper.ToBatchGetItemRequest(tableName, pending, options);
                var response = await DynamoDBRequestExecutor
                    .ExecuteAsync(() => _client.BatchGetItemAsync(request, cancellationToken))
                    .ConfigureAwait(false);
                items.AddRange(response.Responses?.Values.SelectMany(found => found) ?? []);
                // UnprocessedKeys has the same form as the request, so the keys left can be sent as they are.
                return response.UnprocessedKeys?.Values.SelectMany(left => left.Keys ?? []).ToList() ?? [];
            }, retries, _timeProvider, cancellationToken).ConfigureAwait(false);
            unprocessed.AddRange(left);
        }

        return new DynamoDBBatchGetResult(items, unprocessed);
    }
}
