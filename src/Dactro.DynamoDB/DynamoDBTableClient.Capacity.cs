namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<TableAutoScalingDescription> GetReplicaAutoScalingAsync(string tableName,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeTableReplicaAutoScalingAsync(
                new DescribeTableReplicaAutoScalingRequest { TableName = tableName }, cancellationToken))
            .ConfigureAwait(false);
        return response.TableAutoScalingDescription;
    }

    /// <inheritdoc />
    public async Task<TableAutoScalingDescription> UpdateReplicaAutoScalingAsync(
        UpdateTableReplicaAutoScalingRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.RequestField(request.TableName, "a TableName", nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateTableReplicaAutoScalingAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.TableAutoScalingDescription;
    }

    /// <inheritdoc />
    public async Task<DynamoDBAccountLimits> GetLimitsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeLimitsAsync(new DescribeLimitsRequest(), cancellationToken))
            .ConfigureAwait(false);
        return new DynamoDBAccountLimits(response.AccountMaxReadCapacityUnits, response.AccountMaxWriteCapacityUnits,
            response.TableMaxReadCapacityUnits, response.TableMaxWriteCapacityUnits);
    }
}
