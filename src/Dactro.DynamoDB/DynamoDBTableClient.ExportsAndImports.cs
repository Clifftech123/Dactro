namespace Dactro.DynamoDB;

public sealed partial class DynamoDBTableClient
{
    /// <inheritdoc />
    public async Task<ExportDescription> ExportAsync(ExportTableToPointInTimeRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.RequestField(request.TableArn, "a TableArn", nameof(request));
        DynamoDBArgumentGuard.RequestField(request.S3Bucket, "an S3Bucket", nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.ExportTableToPointInTimeAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.ExportDescription;
    }

    /// <inheritdoc />
    public async Task<ExportDescription> GetExportAsync(string exportArn, CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(exportArn, nameof(exportArn));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeExportAsync(new DescribeExportRequest { ExportArn = exportArn },
                cancellationToken))
            .ConfigureAwait(false);
        return response.ExportDescription;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ExportSummary> GetExportsAsync(string? tableArn = null,
        CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListExportsAsync(
                new ListExportsRequest { TableArn = tableArn, NextToken = token }, cancel),
            page => page.ExportSummaries, page => page.NextToken, cancellationToken);

    /// <inheritdoc />
    public async Task<ImportTableDescription> ImportAsync(ImportTableRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.S3BucketSource is null || string.IsNullOrWhiteSpace(request.S3BucketSource.S3Bucket))
            throw new ArgumentException("The request needs an S3BucketSource with a bucket.", nameof(request));
        if (request.TableCreationParameters is null)
            throw new ArgumentException("The request needs TableCreationParameters for the new table.",
                nameof(request));
        DynamoDBArgumentGuard.NewName(request.TableCreationParameters.TableName, nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.ImportTableAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.ImportTableDescription;
    }

    /// <inheritdoc />
    public async Task<ImportTableDescription> GetImportAsync(string importArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(importArn, nameof(importArn));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeImportAsync(new DescribeImportRequest { ImportArn = importArn },
                cancellationToken))
            .ConfigureAwait(false);
        return response.ImportTableDescription;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<ImportSummary> GetImportsAsync(string? tableArn = null,
        CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListImportsAsync(
                new ListImportsRequest { TableArn = tableArn, NextToken = token }, cancel),
            page => page.ImportSummaryList, page => page.NextToken, cancellationToken);

    /// <inheritdoc />
    public async Task<BulkOperationDescription> StartBulkPutItemsAsync(StartBulkPutItemsRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        DynamoDBArgumentGuard.RequestField(request.TableName, "a TableName", nameof(request));
        if (request.InputS3Configuration is null || request.OutputS3Configuration is null)
            throw new ArgumentException("The request needs InputS3Configuration and OutputS3Configuration.",
                nameof(request));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.StartBulkPutItemsAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.BulkOperationDescription;
    }

    /// <inheritdoc />
    public async Task<BulkOperationDescription> GetBulkOperationAsync(string bulkOperationArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(bulkOperationArn, nameof(bulkOperationArn));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.DescribeBulkOperationAsync(
                new DescribeBulkOperationRequest { BulkOperationArn = bulkOperationArn }, cancellationToken))
            .ConfigureAwait(false);
        return response.BulkOperationDescription;
    }

    /// <inheritdoc />
    public IAsyncEnumerable<BulkOperationSummary> GetBulkOperationsAsync(
        CancellationToken cancellationToken = default) =>
        DynamoDBPager.ReadAllAsync(
            (token, cancel) => _client.ListBulkOperationsAsync(new ListBulkOperationsRequest { NextToken = token },
                cancel),
            page => page.BulkOperationsSummaryList, page => page.NextToken, cancellationToken);

    /// <inheritdoc />
    public async Task<BulkOperationStatus> CancelBulkOperationAsync(string bulkOperationArn,
        CancellationToken cancellationToken = default)
    {
        DynamoDBArgumentGuard.ResourceArn(bulkOperationArn, nameof(bulkOperationArn));
        cancellationToken.ThrowIfCancellationRequested();

        var response = await DynamoDBRequestExecutor
            .ExecuteAsync(() => _client.CancelBulkOperationAsync(
                new CancelBulkOperationRequest { BulkOperationArn = bulkOperationArn }, cancellationToken))
            .ConfigureAwait(false);
        return response.BulkOperationStatus;
    }
}
