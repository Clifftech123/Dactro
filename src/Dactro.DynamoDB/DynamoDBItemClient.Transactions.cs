namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public async Task TransactWriteAsync(IEnumerable<TransactWriteItem> actions, string? clientRequestToken = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(actions);
        var all = actions.ToList();
        DynamoDBArgumentGuard.TransactionActions(all.Count, nameof(actions));
        foreach (var action in all)
        {
            ArgumentNullException.ThrowIfNull(action, nameof(actions));
            var kinds = (action.Put is null ? 0 : 1) + (action.Update is null ? 0 : 1) +
                (action.Delete is null ? 0 : 1) + (action.ConditionCheck is null ? 0 : 1);
            if (kinds != 1)
                throw new ArgumentException(
                    "Each action sets exactly one of Put, Update, Delete and ConditionCheck.", nameof(actions));
        }

        DynamoDBArgumentGuard.ClientRequestToken(clientRequestToken, nameof(clientRequestToken));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new TransactWriteItemsRequest { TransactItems = all, ClientRequestToken = clientRequestToken };
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.TransactWriteItemsAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Dictionary<string, AttributeValue>?>> TransactGetAsync(
        IEnumerable<TransactGetItem> items, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        var all = items.ToList();
        DynamoDBArgumentGuard.TransactionActions(all.Count, nameof(items));
        foreach (var item in all)
        {
            if (item?.Get is null)
                throw new ArgumentException("Each item sets Get, with a table name and a key.", nameof(items));
        }

        cancellationToken.ThrowIfCancellationRequested();

        var request = new TransactGetItemsRequest { TransactItems = all };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.TransactGetItemsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return ToItems(response.Responses);
    }

    // Responses come in the order of the request, with an empty response for a key that has no item.
    private static List<Dictionary<string, AttributeValue>?> ToItems(List<ItemResponse>? responses) =>
        responses?.Select(response => response?.Item is { Count: > 0 } item ? item : null).ToList() ?? [];
}
