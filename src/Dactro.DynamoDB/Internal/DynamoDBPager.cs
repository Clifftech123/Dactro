namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Streams a DynamoDB list that continues with a token, such as ListTables or ListBackups.
/// </summary>
internal static class DynamoDBPager
{
    // The next page is asked for only when the items of the one before have been enumerated.
    internal static async IAsyncEnumerable<TItem> ReadAllAsync<TResponse, TItem>(
        Func<string?, CancellationToken, Task<TResponse>> sendPage, Func<TResponse, IEnumerable<TItem>?> getItems,
        Func<TResponse, string?> getNextToken, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string? token = null;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await DynamoDBRequestExecutor
                .ExecuteAsync(() => sendPage(token, cancellationToken))
                .ConfigureAwait(false);
            foreach (var item in getItems(page) ?? [])
                yield return item;
            token = getNextToken(page);
        } while (!string.IsNullOrEmpty(token));
    }
}
