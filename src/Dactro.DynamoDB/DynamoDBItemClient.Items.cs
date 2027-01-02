namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public async Task PutAsync(string tableName, IDictionary<string, AttributeValue> item,
        DynamoDBWriteOptions? options = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Item(item);
        cancellationToken.ThrowIfCancellationRequested();

        var request = PutItemRequestMapper.ToPutItemRequest(tableName, item, options);
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.PutItemAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, AttributeValue>?> GetAsync(string tableName,
        IDictionary<string, AttributeValue> key, DynamoDBGetOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = GetItemRequestMapper.ToGetItemRequest(tableName, key, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.GetItemAsync(request, cancellationToken))
            .ConfigureAwait(false);

        // DynamoDB answers a key with no item with an empty response, not an error.
        return response.Item is { Count: > 0 } found ? found : null;
    }

    /// <inheritdoc />
    public async Task<Dictionary<string, AttributeValue>> UpdateAsync(string tableName,
        IDictionary<string, AttributeValue> key, string updateExpression, DynamoDBWriteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Key(key);
        DynamoDBArgumentGuard.Expression(updateExpression, nameof(updateExpression));
        cancellationToken.ThrowIfCancellationRequested();

        var request = UpdateItemRequestMapper.ToUpdateItemRequest(tableName, key, updateExpression, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateItemAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.Attributes ?? [];
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string tableName, IDictionary<string, AttributeValue> key,
        DynamoDBWriteOptions? options = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        // DeleteItem succeeds when no item has the key, so there is no "not found" error to turn into nothing.
        var request = DeleteItemRequestMapper.ToDeleteItemRequest(tableName, key, options);
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.DeleteItemAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
