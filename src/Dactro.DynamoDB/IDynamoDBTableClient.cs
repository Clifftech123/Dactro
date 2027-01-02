namespace Dactro.DynamoDB;

/// <summary>
/// Creates, changes and deletes Amazon DynamoDB tables, and manages their time to live, backups, point-in-time
/// recovery, exports, imports, bulk loads, Kinesis streaming, Contributor Insights, tags, resource policies and replica
/// auto scaling.
/// </summary>
/// <remarks>
/// Register it with <c>AddDynamoDB()</c>. The guide is at
/// https://github.com/Clifftech123/Dactro/blob/main/docs/dynamodb.md. Settings with many options, such as a new table
/// or an import, take the AWS SDK's own request types, so the AWS documentation applies as written. When AWS returns an
/// error, an <see cref="AwsServiceException"/> will be thrown with the status code, error code and request ID.
/// </remarks>
public interface IDynamoDBTableClient
{
    /// <summary>
    /// The <see cref="CreateAsync"/> operation creates a table from the AWS SDK's <see cref="CreateTableRequest"/>.
    /// </summary>
    /// <remarks>
    /// The table starts in the <c>CREATING</c> state and takes items only once <see cref="GetAsync"/> shows it
    /// <c>ACTIVE</c>. The request names the key schema, attribute definitions, billing mode, indexes, streams,
    /// encryption, tags and warm throughput, as the CreateTable reference describes. Needs the
    /// <c>dynamodb:CreateTable</c> permission, and <c>dynamodb:TagResource</c> with tags.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="CreateTableRequest"/> with the table's settings.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableDescription"/> of the new table.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has a table name that is not 3 to 255 letters, digits, underscores, hyphens and
    /// periods, or a key schema without 1 or 2 keys.
    /// </exception>
    Task<TableDescription> CreateAsync(CreateTableRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CreateIfNotExistsAsync"/> operation creates a table unless a table with its name already exists.
    /// </summary>
    /// <remarks>
    /// It does not compare the settings of an existing table with the request. Needs the <c>dynamodb:CreateTable</c>
    /// permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="CreateTableRequest"/> with the table's settings.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the table was created; <c>false</c> when a table with the name already existed.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has a table name that is not valid, or a key schema without 1 or 2 keys.
    /// </exception>
    Task<bool> CreateIfNotExistsAsync(CreateTableRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetAsync"/> operation reads a table's settings and state.
    /// </summary>
    /// <remarks>
    /// When the table does not exist, the <see cref="AwsServiceException.ErrorCode"/> is
    /// <c>ResourceNotFoundException</c>. Needs the <c>dynamodb:DescribeTable</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableDescription"/>, with its status, key schema, indexes, replicas and size.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<TableDescription> GetAsync(string tableName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExistsAsync"/> operation checks whether a table exists, in any state.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeTable</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// <c>true</c> when the table exists.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<bool> ExistsAsync(string tableName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateAsync"/> operation changes a table with the AWS SDK's <see cref="UpdateTableRequest"/>.
    /// </summary>
    /// <remarks>
    /// One call changes the billing mode or throughput, creates or deletes a global secondary index, turns streams on
    /// or off, changes encryption or the table class, turns deletion protection on or off, or adds and removes replicas
    /// with <c>ReplicaUpdates</c>, the current way to manage global tables. Needs the <c>dynamodb:UpdateTable</c>
    /// permission, and for replicas the permissions the UpdateTable reference lists.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="UpdateTableRequest"/> with the table name and the changes.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableDescription"/> after the change started.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no table name.
    /// </exception>
    Task<TableDescription> UpdateAsync(UpdateTableRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteAsync"/> operation deletes a table and every item in it. Nothing happens when the table
    /// does not exist.
    /// </summary>
    /// <remarks>
    /// A table already being deleted is not an error. A table still being created or updated returns
    /// <c>ResourceInUseException</c>, and one with deletion protection on is kept and an error returned. Needs the
    /// <c>dynamodb:DeleteTable</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when DynamoDB has started deleting the table.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task DeleteAsync(string tableName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTableNamesAsync"/> operation streams the names of every table in the client's Region.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListTables</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of table names.
    /// </returns>
    IAsyncEnumerable<string> GetTableNamesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTimeToLiveAsync"/> operation reads whether time to live is on, and its attribute.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeTimeToLive</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TimeToLiveDescription"/> with the status and the attribute name.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<TimeToLiveDescription> GetTimeToLiveAsync(string tableName, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetTimeToLiveAsync"/> operation turns time to live on or off. Items whose attribute holds a past
    /// Unix time, in seconds, are deleted.
    /// </summary>
    /// <remarks>
    /// Expired items are deleted in the background, usually within a few days, at no charge. A change takes up to an
    /// hour, and another change to the same table in that hour returns <c>ValidationException</c>. Needs the
    /// <c>dynamodb:UpdateTimeToLive</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="attributeName">
    /// The attribute that holds each item's expiry time, as a Number of seconds since the Unix epoch.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to turn time to live on, <c>false</c> to turn it off.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the change is accepted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="attributeName"/> is blank.
    /// </exception>
    Task SetTimeToLiveAsync(string tableName, string attributeName, bool enabled,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CreateBackupAsync"/> operation makes an on-demand backup of a table.
    /// </summary>
    /// <remarks>
    /// The backup is kept until you delete it. Needs the <c>dynamodb:CreateBackup</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="backupName">
    /// The name of the backup: 3 to 255 letters, digits, underscores, hyphens and periods.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BackupDetails"/> with the backup's ARN and status.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank, or <paramref name="backupName"/> is not a valid name.
    /// </exception>
    Task<BackupDetails> CreateBackupAsync(string tableName, string backupName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetBackupAsync"/> operation reads a backup, and the table it was made from.
    /// </summary>
    /// <remarks>
    /// When the backup does not exist, the <see cref="AwsServiceException.ErrorCode"/> is
    /// <c>BackupNotFoundException</c>. Needs the <c>dynamodb:DescribeBackup</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="backupArn">
    /// The ARN of the backup.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BackupDescription"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="backupArn"/> is blank.
    /// </exception>
    Task<BackupDescription> GetBackupAsync(string backupArn, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteBackupAsync"/> operation deletes an on-demand backup. Nothing happens when it does not
    /// exist.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DeleteBackup</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="backupArn">
    /// The ARN of the backup.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the backup is deleted.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="backupArn"/> is blank.
    /// </exception>
    Task DeleteBackupAsync(string backupArn, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetBackupsAsync"/> operation streams the backups of one table, or of every table.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListBackups</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="options">
    /// Optional <see cref="DynamoDBGetBackupsOptions"/> for the table, the kind of backup and when it was made.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of the AWS SDK's <see cref="BackupSummary"/>.
    /// </returns>
    IAsyncEnumerable<BackupSummary> GetBackupsAsync(DynamoDBGetBackupsOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="RestoreFromBackupAsync"/> operation creates a new table from a backup.
    /// </summary>
    /// <remarks>
    /// Auto scaling, IAM policies, alarms, tags, streams and time to live are not restored; set them on the new table.
    /// Needs <c>dynamodb:RestoreTableFromBackup</c>, with <c>dynamodb:BatchWriteItem</c>, <c>dynamodb:PutItem</c>,
    /// <c>dynamodb:UpdateItem</c>, <c>dynamodb:DeleteItem</c>, <c>dynamodb:GetItem</c>, <c>dynamodb:Query</c> and
    /// <c>dynamodb:Scan</c> on the new table.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="RestoreTableFromBackupRequest"/> with the backup ARN and the new table's name.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableDescription"/> of the new table.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no backup ARN, or a target table name that is not valid.
    /// </exception>
    Task<TableDescription> RestoreFromBackupAsync(RestoreTableFromBackupRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetContinuousBackupsAsync"/> operation reads whether point-in-time recovery is on, and the window
    /// it can restore from.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeContinuousBackups</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="ContinuousBackupsDescription"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<ContinuousBackupsDescription> GetContinuousBackupsAsync(string tableName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetPointInTimeRecoveryAsync"/> operation turns point-in-time recovery on or off.
    /// </summary>
    /// <remarks>
    /// With it on, the table can be restored to any second of the recovery period, 35 days by default. Needs the
    /// <c>dynamodb:UpdateContinuousBackups</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to turn point-in-time recovery on, <c>false</c> to turn it off.
    /// </param>
    /// <param name="recoveryPeriodInDays">
    /// Optional number of days to keep, from 1 to 35. By default, 35.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="ContinuousBackupsDescription"/> after the change.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="recoveryPeriodInDays"/> is not from 1 to 35.
    /// </exception>
    Task<ContinuousBackupsDescription> SetPointInTimeRecoveryAsync(string tableName, bool enabled,
        int? recoveryPeriodInDays = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="RestoreToPointInTimeAsync"/> operation creates a new table from a table as it was at a point in
    /// time.
    /// </summary>
    /// <remarks>
    /// The source needs point-in-time recovery on. As with a backup, settings such as auto scaling, tags, streams and
    /// time to live are not restored. Needs <c>dynamodb:RestoreTableToPointInTime</c>, with the item permissions
    /// <see cref="RestoreFromBackupAsync"/> lists on the new table.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="RestoreTableToPointInTimeRequest"/> with the source, the time and the new table's name.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableDescription"/> of the new table.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no source table, or a target table name that is not valid.
    /// </exception>
    Task<TableDescription> RestoreToPointInTimeAsync(RestoreTableToPointInTimeRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ExportAsync"/> operation exports a table, as it was at a point in time, to Amazon S3.
    /// </summary>
    /// <remarks>
    /// The table needs point-in-time recovery on. An export reads no table capacity. Set <c>ExportType</c> to
    /// <c>INCREMENTAL_EXPORT</c> to export only what changed in a time range. Needs
    /// <c>dynamodb:ExportTableToPointInTime</c>, and write access to the bucket.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="ExportTableToPointInTimeRequest"/> with the table ARN, the bucket and the format.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ExportDescription"/> of the export, which runs in the background.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no table ARN or no bucket.
    /// </exception>
    Task<ExportDescription> ExportAsync(ExportTableToPointInTimeRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetExportAsync"/> operation reads the state of an export.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeExport</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="exportArn">
    /// The ARN of the export.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ExportDescription"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="exportArn"/> is blank.
    /// </exception>
    Task<ExportDescription> GetExportAsync(string exportArn, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetExportsAsync"/> operation streams the exports of the past 90 days.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListExports</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableArn">
    /// Optional ARN of a table, to list only its exports.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of the AWS SDK's <see cref="ExportSummary"/>.
    /// </returns>
    IAsyncEnumerable<ExportSummary> GetExportsAsync(string? tableArn = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="ImportAsync"/> operation creates a new table from data in Amazon S3.
    /// </summary>
    /// <remarks>
    /// The data can be CSV, DynamoDB JSON or Amazon Ion, compressed with GZIP or ZSTD. An import always creates a new
    /// table. Needs <c>dynamodb:ImportTable</c>, <c>s3:GetObject</c> and <c>s3:ListBucket</c> on the source, and
    /// CloudWatch Logs permissions for the import log.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="ImportTableRequest"/> with the source, the format and the new table's settings.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ImportTableDescription"/> of the import, which runs in the background.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no source bucket, no table creation parameters, or a table name that is not
    /// valid.
    /// </exception>
    Task<ImportTableDescription> ImportAsync(ImportTableRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetImportAsync"/> operation reads the state of an import.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeImport</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="importArn">
    /// The ARN of the import.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="ImportTableDescription"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="importArn"/> is blank.
    /// </exception>
    Task<ImportTableDescription> GetImportAsync(string importArn, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetImportsAsync"/> operation streams the imports of the past 90 days.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListImports</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableArn">
    /// Optional ARN of a table, to list only its imports.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of the AWS SDK's <see cref="ImportSummary"/>.
    /// </returns>
    IAsyncEnumerable<ImportSummary> GetImportsAsync(string? tableArn = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="StartBulkPutItemsAsync"/> operation starts loading items from Amazon S3 into an existing table.
    /// </summary>
    /// <remarks>
    /// It runs in the background; follow it with <see cref="GetBulkOperationAsync"/>. Send the same <c>ClientToken</c>
    /// to retry safely for 8 hours. Needs the <c>dynamodb:BulkPutItems</c> and <c>dynamodb:StartBulkOperation</c>
    /// permissions, and access to the input and output buckets.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="StartBulkPutItemsRequest"/> with the table and the input and output locations.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BulkOperationDescription"/> of the operation.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no table name, or no input or output configuration.
    /// </exception>
    Task<BulkOperationDescription> StartBulkPutItemsAsync(StartBulkPutItemsRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetBulkOperationAsync"/> operation reads the progress of a bulk operation.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeBulkOperation</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bulkOperationArn">
    /// The ARN of the bulk operation.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BulkOperationDescription"/> with its status and counts.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bulkOperationArn"/> is blank.
    /// </exception>
    Task<BulkOperationDescription> GetBulkOperationAsync(string bulkOperationArn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetBulkOperationsAsync"/> operation streams the bulk operations of the past 90 days.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListBulkOperations</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of the AWS SDK's <see cref="BulkOperationSummary"/>.
    /// </returns>
    IAsyncEnumerable<BulkOperationSummary> GetBulkOperationsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="CancelBulkOperationAsync"/> operation stops a bulk operation.
    /// </summary>
    /// <remarks>
    /// Items already written stay in the table. Needs the <c>dynamodb:CancelBulkOperation</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="bulkOperationArn">
    /// The ARN of the bulk operation.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="BulkOperationStatus"/>, usually <c>CANCELLING</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="bulkOperationArn"/> is blank.
    /// </exception>
    Task<BulkOperationStatus> CancelBulkOperationAsync(string bulkOperationArn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="EnableKinesisStreamingAsync"/> operation starts sending every change of a table to a Kinesis data
    /// stream.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:EnableKinesisStreamingDestination</c> permission, and permission to write to the stream.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="streamArn">
    /// The ARN of the Kinesis data stream.
    /// </param>
    /// <param name="precision">
    /// Optional precision of each record's creation time: milliseconds, the default, or microseconds.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DestinationStatus"/>, usually <c>ENABLING</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="streamArn"/> is blank.
    /// </exception>
    Task<DestinationStatus> EnableKinesisStreamingAsync(string tableName, string streamArn,
        ApproximateCreationDateTimePrecision? precision = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateKinesisStreamingAsync"/> operation changes the creation time precision of the records a
    /// table sends to a Kinesis data stream.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:UpdateKinesisStreamingDestination</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="streamArn">
    /// The ARN of the Kinesis data stream.
    /// </param>
    /// <param name="precision">
    /// The precision of each record's creation time.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DestinationStatus"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="streamArn"/> is blank.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="precision"/> is <c>null</c>.
    /// </exception>
    Task<DestinationStatus> UpdateKinesisStreamingAsync(string tableName, string streamArn,
        ApproximateCreationDateTimePrecision precision, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DisableKinesisStreamingAsync"/> operation stops sending a table's changes to a Kinesis data
    /// stream.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DisableKinesisStreamingDestination</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="streamArn">
    /// The ARN of the Kinesis data stream.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DestinationStatus"/>, usually <c>DISABLING</c>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> or <paramref name="streamArn"/> is blank.
    /// </exception>
    Task<DestinationStatus> DisableKinesisStreamingAsync(string tableName, string streamArn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetKinesisStreamingDestinationsAsync"/> operation reads the Kinesis data streams a table sends
    /// its changes to.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeKinesisStreamingDestination</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A list of the AWS SDK's <see cref="KinesisDataStreamDestination"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<IReadOnlyList<KinesisDataStreamDestination>> GetKinesisStreamingDestinationsAsync(string tableName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetContributorInsightsAsync"/> operation reads the CloudWatch Contributor Insights settings of a
    /// table or index.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeContributorInsights</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="indexName">
    /// Optional name of a global secondary index. By default the table itself.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBContributorInsights"/> with the status, mode and rules.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<DynamoDBContributorInsights> GetContributorInsightsAsync(string tableName, string? indexName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetContributorInsightsAsync"/> operation turns CloudWatch Contributor Insights on or off for a
    /// table or index, to see its most used and most throttled keys.
    /// </summary>
    /// <remarks>
    /// Contributor Insights is charged by CloudWatch. Needs the <c>dynamodb:UpdateContributorInsights</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="enabled">
    /// <c>true</c> to turn it on, <c>false</c> to turn it off.
    /// </param>
    /// <param name="indexName">
    /// Optional name of a global secondary index. By default the table itself.
    /// </param>
    /// <param name="mode">
    /// Optional mode: every access, the default, or only throttled keys.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="ContributorInsightsStatus"/> after the change.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<ContributorInsightsStatus> SetContributorInsightsAsync(string tableName, bool enabled,
        string? indexName = null,
        ContributorInsightsMode? mode = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetContributorInsightsSummariesAsync"/> operation streams the Contributor Insights settings of
    /// every table and index, or of one table.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListContributorInsights</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// Optional name of a table, to list only its table and indexes.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// An <see cref="IAsyncEnumerable{T}"/> of the AWS SDK's <see cref="ContributorInsightsSummary"/>.
    /// </returns>
    IAsyncEnumerable<ContributorInsightsSummary> GetContributorInsightsSummariesAsync(string? tableName = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetTagsAsync"/> operation reads the tags of a table or other DynamoDB resource.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:ListTagsOfResource</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table, index or stream.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A dictionary of tag keys and values; empty when there are none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> is blank.
    /// </exception>
    Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string resourceArn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="AddTagsAsync"/> operation adds tags to a resource, replacing the value of a key it already has.
    /// </summary>
    /// <remarks>
    /// A resource has at most 50 tags, with keys up to 128 characters and values up to 256. Keys starting with
    /// <c>aws:</c> are reserved. Needs the <c>dynamodb:TagResource</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table, index or stream.
    /// </param>
    /// <param name="tags">
    /// The tags to add: 1 to 50 keys and values.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the tags are added.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> is blank, or <paramref name="tags"/> has no tags, more than 50, or a key or value
    /// that is too long.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="tags"/> is <c>null</c>.
    /// </exception>
    Task AddTagsAsync(string resourceArn, IDictionary<string, string> tags,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="RemoveTagsAsync"/> operation removes tags from a resource. Keys it does not have are skipped.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:UntagResource</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table, index or stream.
    /// </param>
    /// <param name="tagKeys">
    /// The keys of the tags to remove.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the tags are removed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> is blank, or <paramref name="tagKeys"/> is empty or has an empty key.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="tagKeys"/> is <c>null</c>.
    /// </exception>
    Task RemoveTagsAsync(string resourceArn, IEnumerable<string> tagKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetResourcePolicyAsync"/> operation reads the resource-based policy of a table or stream.
    /// </summary>
    /// <remarks>
    /// Policies are eventually consistent: for a few minutes after a change, this may still return the policy before
    /// it, or <c>null</c> right after one was set. Needs the <c>dynamodb:GetResourcePolicy</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table or stream.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBResourcePolicy"/> with the policy and its revision, or <c>null</c> when there is none.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> is blank.
    /// </exception>
    Task<DynamoDBResourcePolicy?> GetResourcePolicyAsync(string resourceArn,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="SetResourcePolicyAsync"/> operation creates or replaces the resource-based policy of a table or
    /// stream.
    /// </summary>
    /// <remarks>
    /// Pass the revision you read as <paramref name="expectedRevisionId"/> so a change made in between is not lost; AWS
    /// returns <c>PolicyNotFoundException</c> when it no longer matches. A policy can be at most 20 KB. Needs the
    /// <c>dynamodb:PutResourcePolicy</c> permission. The change is applied asynchronously: DynamoDB may keep applying
    /// the previous policy for a few minutes, and the table cannot be changed or deleted until it is done.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table or stream.
    /// </param>
    /// <param name="policy">
    /// The policy document, in JSON.
    /// </param>
    /// <param name="expectedRevisionId">
    /// Optional revision the current policy must have.
    /// </param>
    /// <param name="confirmRemoveSelfResourceAccess">
    /// <c>true</c> to set a policy that takes away the caller's own access to change the policy. By default such a
    /// policy is refused, so the caller cannot lock itself out.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="string"/> with the revision ID of the new policy.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> or <paramref name="policy"/> is blank.
    /// </exception>
    Task<string> SetResourcePolicyAsync(string resourceArn, string policy, string? expectedRevisionId = null,
        bool confirmRemoveSelfResourceAccess = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="DeleteResourcePolicyAsync"/> operation removes the resource-based policy of a table or stream.
    /// Nothing happens when there is none.
    /// </summary>
    /// <remarks>
    /// With <paramref name="expectedRevisionId"/>, a policy with another revision, or none, is kept and the
    /// <see cref="AwsServiceException.ErrorCode"/> is <c>PolicyNotFoundException</c>. Needs the
    /// <c>dynamodb:DeleteResourcePolicy</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="resourceArn">
    /// The ARN of the table or stream.
    /// </param>
    /// <param name="expectedRevisionId">
    /// Optional revision the current policy must have. Without it, the policy is removed whatever its revision.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="Task"/> that completes when the policy is removed.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="resourceArn"/> is blank.
    /// </exception>
    Task DeleteResourcePolicyAsync(string resourceArn, string? expectedRevisionId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetReplicaAutoScalingAsync"/> operation reads the auto scaling settings of a global table's
    /// replicas.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeTableReplicaAutoScaling</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="tableName">
    /// The name or ARN of the table.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableAutoScalingDescription"/>.
    /// </returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="tableName"/> is blank.
    /// </exception>
    Task<TableAutoScalingDescription> GetReplicaAutoScalingAsync(string tableName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="UpdateReplicaAutoScalingAsync"/> operation changes the auto scaling settings of a global table,
    /// its indexes and its replicas.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:UpdateTableReplicaAutoScaling</c> permission, and the Application Auto Scaling permissions
    /// it uses.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="request">
    /// The AWS SDK's <see cref="UpdateTableReplicaAutoScalingRequest"/> with the table and the new settings.
    /// </param>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="TableAutoScalingDescription"/> after the change.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="request"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="request"/> has no table name.
    /// </exception>
    Task<TableAutoScalingDescription> UpdateReplicaAutoScalingAsync(UpdateTableReplicaAutoScalingRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The <see cref="GetLimitsAsync"/> operation reads the provisioned capacity limits of the account in the client's
    /// Region.
    /// </summary>
    /// <remarks>
    /// Needs the <c>dynamodb:DescribeLimits</c> permission.
    /// A <see cref="AwsServiceException"/> will be thrown if a failure occurs.
    /// </remarks>
    /// <param name="cancellationToken">
    /// Optional <see cref="CancellationToken"/> to propagate notifications that the operation should be cancelled.
    /// </param>
    /// <returns>
    /// A <see cref="DynamoDBAccountLimits"/> with the account and table limits.
    /// </returns>
    Task<DynamoDBAccountLimits> GetLimitsAsync(CancellationToken cancellationToken = default);
}
