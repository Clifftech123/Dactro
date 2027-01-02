using Amazon.Runtime;

namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<TableDescription> CreateAsync(CreateTableRequest request,
        CancellationToken cancellationToken = default)
    {
        CheckCreate(request);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.CreateTableAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.TableDescription;
    }

    /// <inheritdoc />
    public async Task<bool> CreateIfNotExistsAsync(CreateTableRequest request,
        CancellationToken cancellationToken = default)
    {
        CheckCreate(request);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _client.CreateTableAsync(request, cancellationToken).ConfigureAwait(false);
            return true;
        }
        // CreateTable answers a name already in use, in any state, with ResourceInUseException.
        catch (ResourceInUseException)
        {
            return false;
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }

    /// <inheritdoc />
    public async Task<TableDescription> GetAsync(string tableName, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeTableAsync(new DescribeTableRequest { TableName = tableName },
                cancellationToken))
            .ConfigureAwait(false);
        return response.Table;
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string tableName, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteOrDefaultAsync(() => _client.DescribeTableAsync(new DescribeTableRequest { TableName = tableName },
                cancellationToken), DynamoDBErrorCodes.ResourceNotFound)
            .ConfigureAwait(false);
        return response is not null;
    }

    /// <inheritdoc />
    public async Task<TableDescription> UpdateAsync(UpdateTableRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.RequestField(request.TableName, "a TableName", nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateTableAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.TableDescription;
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string tableName, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        // Delete promises nothing happens for a table that does not exist.
        await DynamoDBRequestExecutor
            .ExecuteOrDefaultAsync(() => _client.DeleteTableAsync(new DeleteTableRequest { TableName = tableName },
                cancellationToken), DynamoDBErrorCodes.ResourceNotFound)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<string> GetTableNamesAsync(CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListTablesAsync(new ListTablesRequest { ExclusiveStartTableName = token },
                cancel),
            page => page.TableNames, page => page.LastEvaluatedTableName, cancellationToken);

    private static void CheckCreate(CreateTableRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.NewName(request.TableName, nameof(request));
        if (request.KeySchema is not { Count: 1 or 2 })
            throw new ArgumentException("A table's KeySchema has a partition key, and optionally a sort key.",
                nameof(request));
    }
}
