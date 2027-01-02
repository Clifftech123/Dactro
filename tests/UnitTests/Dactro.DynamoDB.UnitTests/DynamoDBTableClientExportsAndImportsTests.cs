using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientExportsAndImportsTests
{
    private const string TableArn = "arn:aws:dynamodb:us-east-1:111122223333:table/orders";
    private const string ExportArn = TableArn + "/export/01700000000000-abcdefgh";
    private const string ImportArn = TableArn + "/import/01700000000000-abcdefgh";
    private const string BulkArn = TableArn + "/bulk-operation/01700000000000-abcdefgh";

    private readonly Faker _faker = FakerExtensions.Seeded(4103);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientExportsAndImportsTests() => _client = new DynamoDBTableClient(_sdk.Object);

    [Fact]
    public async Task ExportAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = new ExportTableToPointInTimeRequest { TableArn = TableArn, S3Bucket = "exports-bucket" };
        var description = new ExportDescription { ExportArn = ExportArn };
        _sdk.Setup(s => s.ExportTableToPointInTimeAsync(request, CancellationToken.None))
            .ReturnsAsync(new ExportTableToPointInTimeResponse { ExportDescription = description });

        Assert.Same(description, await _client.ExportAsync(request));
    }

    [Fact]
    public async Task ExportAsync_NoBucket_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.ExportAsync(new ExportTableToPointInTimeRequest { TableArn = TableArn }));

    [Fact]
    public async Task ExportAsync_RecoveryOff_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ExportTableToPointInTimeAsync(It.IsAny<ExportTableToPointInTimeRequest>(),
                CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("PointInTimeRecoveryUnavailableException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.ExportAsync(
            new ExportTableToPointInTimeRequest { TableArn = TableArn, S3Bucket = "exports-bucket" }));
    }

    [Fact]
    public async Task GetExportAsync_Arn_ReturnsTheDescription()
    {
        var description = new ExportDescription { ExportStatus = ExportStatus.COMPLETED };
        _sdk.Setup(s => s.DescribeExportAsync(It.Is<DescribeExportRequest>(r => r.ExportArn == ExportArn),
                CancellationToken.None))
            .ReturnsAsync(new DescribeExportResponse { ExportDescription = description });

        Assert.Same(description, await _client.GetExportAsync(ExportArn));
    }

    [Fact]
    public async Task GetExportsAsync_TwoPages_StreamsEveryExportForTheTable()
    {
        var sent = new List<ListExportsRequest>();
        _sdk.Setup(s => s.ListExportsAsync(It.IsAny<ListExportsRequest>(), CancellationToken.None))
            .ReturnsAsync((ListExportsRequest request, CancellationToken _) =>
            {
                sent.Add(request);
                return sent.Count == 1
                    ? new ListExportsResponse { ExportSummaries = [new ExportSummary()], NextToken = "next" }
                    : new ListExportsResponse { ExportSummaries = [new ExportSummary(), new ExportSummary()] };
            });

        var exports = await _client.GetExportsAsync(TableArn).ToListAsync();

        Assert.Equal(3, exports.Count);
        Assert.All(sent, request => Assert.Equal(TableArn, request.TableArn));
        Assert.Equal([null, "next"], sent.Select(request => request.NextToken));
    }

    [Fact]
    public async Task ImportAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = new ImportTableRequest
        {
            S3BucketSource = new S3BucketSource { S3Bucket = "imports-bucket" },
            InputFormat = InputFormat.CSV,
            TableCreationParameters = new TableCreationParameters
            {
                TableName = "orders-imported",
                KeySchema = [new KeySchemaElement("pk", KeyType.HASH)],
                AttributeDefinitions = [new AttributeDefinition("pk", ScalarAttributeType.S)],
                BillingMode = BillingMode.PAY_PER_REQUEST,
            },
        };
        var description = new ImportTableDescription { ImportArn = ImportArn };
        _sdk.Setup(s => s.ImportTableAsync(request, CancellationToken.None))
            .ReturnsAsync(new ImportTableResponse { ImportTableDescription = description });

        Assert.Same(description, await _client.ImportAsync(request));
    }

    [Fact]
    public async Task ImportAsync_NoSource_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ImportAsync(new ImportTableRequest
        {
            TableCreationParameters = new TableCreationParameters { TableName = "orders-imported" },
        }));

    [Fact]
    public async Task ImportAsync_NoTableParameters_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ImportAsync(new ImportTableRequest
        {
            S3BucketSource = new S3BucketSource { S3Bucket = "imports-bucket" },
        }));

    [Fact]
    public async Task GetImportAsync_Arn_ReturnsTheDescription()
    {
        var description = new ImportTableDescription { ImportStatus = ImportStatus.COMPLETED };
        _sdk.Setup(s => s.DescribeImportAsync(It.Is<DescribeImportRequest>(r => r.ImportArn == ImportArn),
                CancellationToken.None))
            .ReturnsAsync(new DescribeImportResponse { ImportTableDescription = description });

        Assert.Same(description, await _client.GetImportAsync(ImportArn));
    }

    [Fact]
    public async Task GetImportAsync_Missing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DescribeImportAsync(It.IsAny<DescribeImportRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ImportNotFoundException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetImportAsync(ImportArn));
    }

    [Fact]
    public async Task GetImportsAsync_OnePage_StreamsEveryImport()
    {
        _sdk.Setup(s => s.ListImportsAsync(It.Is<ListImportsRequest>(r => r.TableArn == null),
                CancellationToken.None))
            .ReturnsAsync(new ListImportsResponse { ImportSummaryList = [new ImportSummary()] });

        Assert.Single(await _client.GetImportsAsync().ToListAsync());
    }

    [Fact]
    public async Task StartBulkPutItemsAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = new StartBulkPutItemsRequest
        {
            TableName = _faker.TableName(),
            InputS3Configuration = new InputS3Configuration(),
            OutputS3Configuration = new OutputS3Configuration(),
        };
        var description = new BulkOperationDescription { BulkOperationArn = BulkArn };
        _sdk.Setup(s => s.StartBulkPutItemsAsync(request, CancellationToken.None))
            .ReturnsAsync(new StartBulkPutItemsResponse { BulkOperationDescription = description });

        Assert.Same(description, await _client.StartBulkPutItemsAsync(request));
    }

    [Fact]
    public async Task StartBulkPutItemsAsync_NoOutput_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.StartBulkPutItemsAsync(
            new StartBulkPutItemsRequest
            {
                TableName = _faker.TableName(),
                InputS3Configuration = new InputS3Configuration(),
            }));

    [Fact]
    public async Task GetBulkOperationAsync_Arn_ReturnsTheDescription()
    {
        var description = new BulkOperationDescription { BulkOperationArn = BulkArn };
        _sdk.Setup(s => s.DescribeBulkOperationAsync(
                It.Is<DescribeBulkOperationRequest>(r => r.BulkOperationArn == BulkArn), CancellationToken.None))
            .ReturnsAsync(new DescribeBulkOperationResponse { BulkOperationDescription = description });

        Assert.Same(description, await _client.GetBulkOperationAsync(BulkArn));
    }

    [Fact]
    public async Task GetBulkOperationsAsync_TwoPages_StreamsEveryOperation()
    {
        var calls = 0;
        _sdk.Setup(s => s.ListBulkOperationsAsync(It.IsAny<ListBulkOperationsRequest>(), CancellationToken.None))
            .ReturnsAsync(() => ++calls == 1
                ? new ListBulkOperationsResponse
                {
                    BulkOperationsSummaryList = [new BulkOperationSummary()],
                    NextToken = "0123456789abcdef",
                }
                : new ListBulkOperationsResponse { BulkOperationsSummaryList = [new BulkOperationSummary()] });

        Assert.Equal(2, (await _client.GetBulkOperationsAsync().ToListAsync()).Count);
    }

    [Fact]
    public async Task CancelBulkOperationAsync_Arn_ReturnsTheStatus()
    {
        _sdk.Setup(s => s.CancelBulkOperationAsync(
                It.Is<CancelBulkOperationRequest>(r => r.BulkOperationArn == BulkArn), CancellationToken.None))
            .ReturnsAsync(new CancelBulkOperationResponse { BulkOperationStatus = BulkOperationStatus.CANCELLING });

        Assert.Equal(BulkOperationStatus.CANCELLING, await _client.CancelBulkOperationAsync(BulkArn));
    }

    [Fact]
    public async Task CancelBulkOperationAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CancelBulkOperationAsync(""));

    [Fact]
    public async Task GetExportAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetExportAsync(ExportArn, cancellation.Token));
    }
}
