namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public IAsyncEnumerable<Dictionary<string, AttributeValue>> ScanAsync(string tableName,
        DynamoDBScanOptions? options = null, CancellationToken cancellationToken = default)
    {
        // Checked here, not inside the iterator, so bad arguments fail at the call and not on first enumeration.
        CheckScan(tableName, options);
        return ScanPagesAsync(tableName, options, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<DynamoDBItemPage> ScanPageAsync(string tableName, DynamoDBScanOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        CheckScan(tableName, options);
        cancellationToken.ThrowIfCancellationRequested();

        var request = ScanRequestMapper.ToScanRequest(tableName, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.ScanAsync(request, cancellationToken))
            .ConfigureAwait(false);
        var next = response.LastEvaluatedKey is { Count: > 0 } key ? key : null;
        return new DynamoDBItemPage(response.Items ?? [], next, response.Count ?? 0,
            response.ScannedCount ?? 0);
    }

    private static void CheckScan(string tableName, DynamoDBScanOptions? options)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Limit(options?.Limit, nameof(options));
        DynamoDBArgumentGuard.Segments(options?.Segment, options?.TotalSegments, nameof(options));
    }

    private async IAsyncEnumerable<Dictionary<string, AttributeValue>> ScanPagesAsync(string tableName,
        DynamoDBScanOptions? options, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        // A request of its own for each enumeration, so enumerating the result again starts from the beginning.
        var request = ScanRequestMapper.ToScanRequest(tableName, options);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await DynamoDBRequestExecutor
                .ExecuteAsync(() => _client.ScanAsync(request, cancellationToken))
                .ConfigureAwait(false);

            foreach (var item in page.Items ?? [])
                yield return item;

            // As with Query, an empty page can still have a LastEvaluatedKey, so the key decides when to stop.
            if (page.LastEvaluatedKey is not { Count: > 0 })
                yield break;
            request.ExclusiveStartKey = page.LastEvaluatedKey;
        }
    }
}
