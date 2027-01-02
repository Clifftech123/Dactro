namespace Dactro.DynamoDB;

public sealed partial class DynamoDBItemClient
{
    /// <inheritdoc />
    public async Task<DynamoDBStatementPage> ExecuteStatementAsync(string statement,
        IEnumerable<AttributeValue>? parameters = null, DynamoDBStatementOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.Statement(statement);
        DynamoDBArgumentGuard.Limit(options?.Limit, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = ExecuteStatementRequestMapper.ToExecuteStatementRequest(statement, parameters, options);
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.ExecuteStatementAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return new DynamoDBStatementPage(response.Items ?? [],
            string.IsNullOrEmpty(response.NextToken) ? null : response.NextToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<BatchStatementResponse>> ExecuteStatementsAsync(
        IEnumerable<BatchStatementRequest> statements, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statements);
        var all = statements.ToList();
        foreach (var statement in all)
        {
            ArgumentNullException.ThrowIfNull(statement, nameof(statements));
            DynamoDBArgumentGuard.Statement(statement.Statement, nameof(statements));
        }

        var responses = new List<BatchStatementResponse>();
        foreach (var batch in all.Chunk(DynamoDBArgumentGuard.MaxStatementsPerBatch))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new BatchExecuteStatementRequest { Statements = [.. batch] };
            var response = await DynamoDBRequestExecutor
                .ExecuteAsync(() => _client.BatchExecuteStatementAsync(request, cancellationToken))
                .ConfigureAwait(false);
            responses.AddRange(response.Responses ?? []);
        }

        return responses;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Dictionary<string, AttributeValue>?>> ExecuteTransactionAsync(
        IEnumerable<ParameterizedStatement> statements, string? clientRequestToken = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(statements);
        var all = statements.ToList();
        DynamoDBArgumentGuard.TransactionActions(all.Count, nameof(statements));
        foreach (var statement in all)
        {
            ArgumentNullException.ThrowIfNull(statement, nameof(statements));
            DynamoDBArgumentGuard.Statement(statement.Statement, nameof(statements));
        }

        DynamoDBArgumentGuard.ClientRequestToken(clientRequestToken, nameof(clientRequestToken));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new ExecuteTransactionRequest
        {
            TransactStatements = all,
            ClientRequestToken = clientRequestToken,
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.ExecuteTransactionAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return ToItems(response.Responses);
    }
}
