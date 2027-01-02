namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<DestinationStatus> EnableKinesisStreamingAsync(string tableName, string streamArn,
        ApproximateCreationDateTimePrecision? precision = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.ResourceArn(streamArn, nameof(streamArn));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new EnableKinesisStreamingDestinationRequest
        {
            TableName = tableName,
            StreamArn = streamArn,
            EnableKinesisStreamingConfiguration = precision is null
                ? null
                : new EnableKinesisStreamingConfiguration { ApproximateCreationDateTimePrecision = precision },
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.EnableKinesisStreamingDestinationAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.DestinationStatus;
    }

    /// <inheritdoc />
    public async Task<DestinationStatus> UpdateKinesisStreamingAsync(string tableName, string streamArn,
        ApproximateCreationDateTimePrecision precision, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.ResourceArn(streamArn, nameof(streamArn));
        ArgumentNullException.ThrowIfNull(precision);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UpdateKinesisStreamingDestinationRequest
        {
            TableName = tableName,
            StreamArn = streamArn,
            UpdateKinesisStreamingConfiguration =
                new UpdateKinesisStreamingConfiguration { ApproximateCreationDateTimePrecision = precision },
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateKinesisStreamingDestinationAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.DestinationStatus;
    }

    /// <inheritdoc />
    public async Task<DestinationStatus> DisableKinesisStreamingAsync(string tableName, string streamArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.ResourceArn(streamArn, nameof(streamArn));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new DisableKinesisStreamingDestinationRequest { TableName = tableName, StreamArn = streamArn };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DisableKinesisStreamingDestinationAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.DestinationStatus;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KinesisDataStreamDestination>> GetKinesisStreamingDestinationsAsync(
        string tableName, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeKinesisStreamingDestinationAsync(
                new DescribeKinesisStreamingDestinationRequest { TableName = tableName }, cancellationToken))
            .ConfigureAwait(false);
        return response.KinesisDataStreamDestinations ?? [];
    }
}
