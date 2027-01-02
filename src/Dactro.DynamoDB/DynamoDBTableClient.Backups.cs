namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<BackupDetails> CreateBackupAsync(string tableName, string backupName,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.NewName(backupName, nameof(backupName));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new CreateBackupRequest { TableName = tableName, BackupName = backupName };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.CreateBackupAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.BackupDetails;
    }

    /// <inheritdoc />
    public async Task<BackupDescription> GetBackupAsync(string backupArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(backupArn, nameof(backupArn));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeBackupAsync(new DescribeBackupRequest { BackupArn = backupArn },
                cancellationToken))
            .ConfigureAwait(false);
        return response.BackupDescription;
    }

    /// <inheritdoc />
    public async Task DeleteBackupAsync(string backupArn, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(backupArn, nameof(backupArn));
        cancellationToken.ThrowIfCancellationRequested();

        // Delete promises nothing happens for a backup that does not exist.
        await DynamoDBRequestExecutor
            .ExecuteOrDefaultAsync(() => _client.DeleteBackupAsync(new DeleteBackupRequest { BackupArn = backupArn },
                cancellationToken), DynamoDBErrorCodes.BackupNotFound)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public IAsyncEnumerable<BackupSummary> GetBackupsAsync(DynamoDBGetBackupsOptions? options = null,
        CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListBackupsAsync(new ListBackupsRequest
            {
                TableName = options?.TableName,
                BackupType = options?.BackupType,
                TimeRangeLowerBound = options?.CreatedAfter?.UtcDateTime,
                TimeRangeUpperBound = options?.CreatedBefore?.UtcDateTime,
                ExclusiveStartBackupArn = token,
            }, cancel),
            page => page.BackupSummaries, page => page.LastEvaluatedBackupArn, cancellationToken);

    /// <inheritdoc />
    public async Task<TableDescription> RestoreFromBackupAsync(RestoreTableFromBackupRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.NewName(request.TargetTableName, nameof(request));
        DynamoDBArgumentGuard.RequestField(request.BackupArn, "a BackupArn", nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.RestoreTableFromBackupAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.TableDescription;
    }

    /// <inheritdoc />
    public async Task<ContinuousBackupsDescription> GetContinuousBackupsAsync(string tableName,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeContinuousBackupsAsync(
                new DescribeContinuousBackupsRequest { TableName = tableName }, cancellationToken))
            .ConfigureAwait(false);
        return response.ContinuousBackupsDescription;
    }

    /// <inheritdoc />
    public async Task<ContinuousBackupsDescription> SetPointInTimeRecoveryAsync(string tableName, bool enabled,
        int? recoveryPeriodInDays = null, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.TableName(tableName);
        DynamoDBArgumentGuard.RecoveryPeriod(recoveryPeriodInDays, nameof(recoveryPeriodInDays));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new UpdateContinuousBackupsRequest
        {
            TableName = tableName,
            PointInTimeRecoverySpecification = new PointInTimeRecoverySpecification
            {
                PointInTimeRecoveryEnabled = enabled,
                RecoveryPeriodInDays = recoveryPeriodInDays,
            },
        };
        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.UpdateContinuousBackupsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.ContinuousBackupsDescription;
    }

    /// <inheritdoc />
    public async Task<TableDescription> RestoreToPointInTimeAsync(RestoreTableToPointInTimeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.NewName(request.TargetTableName, nameof(request));
        if (string.IsNullOrWhiteSpace(request.SourceTableName) && string.IsNullOrWhiteSpace(request.SourceTableArn))
            throw new ArgumentException("The request needs SourceTableName or SourceTableArn.", nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.RestoreTableToPointInTimeAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.TableDescription;
    }
}
