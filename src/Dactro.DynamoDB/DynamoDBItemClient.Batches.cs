namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    // Used when the SDK client has no config, as a test double may not. The AWS SDK's standard mode makes 3 attempts.
    private const int DefaultRetries = 2;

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
        var retries = Math.Max(0, _client.Config?.MaxErrorRetry ?? DefaultRetries);
        var unprocessed = new List<Dictionary<string, AttributeValue>>();

        foreach (var batch in requests.Chunk(DynamoDBArgumentGuard.MaxRequestsPerBatchWrite))
        {
            List<WriteRequest> pending = [.. batch];
            for (var attempt = 0; pending.Count > 0; attempt++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var request = BatchWriteItemRequestMapper.ToBatchWriteItemRequest(tableName, pending);
                var response = await DynamoDBRequestExecutor
                    .ExecuteAsync(() => _client.BatchWriteItemAsync(request, cancellationToken))
                    .ConfigureAwait(false);

                // UnprocessedItems has the same form as the request, so what is left can be sent as it is.
                pending = response.UnprocessedItems?.Values.SelectMany(left => left).ToList() ?? [];
                if (pending.Count == 0)
                    break;
                if (attempt >= retries)
                {
                    unprocessed.AddRange(pending.Select(left => left.GetItemOrKey()));
                    break;
                }

                await Task.Delay(BatchWriteBackoff.GetDelay(attempt, Random.Shared), _timeProvider, cancellationToken)
                    .ConfigureAwait(false);
            }
        }

        return new DynamoDBBatchWriteResult(unprocessed);
    }
}
