namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<DynamoDBVectorMatch>> SearchVectorsAsync(string tableName, string indexName,
        IEnumerable<AttributeValue> searchVector, int topK, DynamoDBVectorSearchOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        ArgumentException.ThrowIfNullOrWhiteSpace(indexName);
        ArgumentNullException.ThrowIfNull(searchVector);
        var vector = searchVector.ToList();
        DynamoDBArgumentGuard.SearchVector(vector, nameof(searchVector));
        DynamoDBArgumentGuard.TopK(topK, nameof(topK));
        cancellationToken.ThrowIfCancellationRequested();

        var request = SearchVectorsRequestMapper.ToSearchVectorsRequest(tableName, indexName, vector, topK, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.SearchVectorsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.SearchResults?.Select(DynamoDBVectorMatchMapper.ToDynamoDBVectorMatch).ToList() ?? [];
    }
}
