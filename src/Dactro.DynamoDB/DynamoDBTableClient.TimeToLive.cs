namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<TimeToLiveDescription> GetTimeToLiveAsync(string tableName,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeTimeToLiveAsync(
                new DescribeTimeToLiveRequest { TableName = tableName }, cancellationToken))
            .ConfigureAwait(false);
        return response.TimeToLiveDescription;
    }

    /// <inheritdoc />
    public async Task SetTimeToLiveAsync(string tableName, string attributeName, bool enabled,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        ArgumentException.ThrowIfNullOrWhiteSpace(attributeName);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UpdateTimeToLiveRequest
        {
            TableName = tableName,
            TimeToLiveSpecification = new TimeToLiveSpecification { AttributeName = attributeName, Enabled = enabled },
        };
        await DynamoDBRequestExecutor.ExecuteAsync(() => _client.UpdateTimeToLiveAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
