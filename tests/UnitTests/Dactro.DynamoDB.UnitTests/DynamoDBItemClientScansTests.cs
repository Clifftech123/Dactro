using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientScansTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4005);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientScansTests() => _client = new DynamoDBItemClient(_sdk.Object);

    [Fact]
    public async Task ScanAsync_TwoPages_StreamsEveryItemAndContinuesFromTheLastKey()
    {
        var table = _faker.TableName();
        var first = new List<Dictionary<string, AttributeValue>> { _faker.Item(), _faker.Item() };
        var second = new List<Dictionary<string, AttributeValue>> { _faker.Item() };
        var lastKey = _faker.ItemKey();
        var starts = new List<Dictionary<string, AttributeValue>?>();
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ReturnsAsync((ScanRequest request, CancellationToken _) =>
            {
                starts.Add(request.ExclusiveStartKey is { Count: > 0 } key ? new(key) : null);
                return starts.Count == 1
                    ? new ScanResponse { Items = first, LastEvaluatedKey = lastKey }
                    : new ScanResponse { Items = second, LastEvaluatedKey = [] };
            });

        var items = await _client.ScanAsync(table).ToListAsync();

        Assert.Equal([.. first, .. second], items);
        Assert.Null(starts[0]);
        Assert.Equal(lastKey, starts[1]);
    }

    [Fact]
    public async Task ScanAsync_EmptyPageWithAKey_KeepsReading()
    {
        var item = _faker.Item();
        var calls = 0;
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ReturnsAsync(() => ++calls == 1
                ? new ScanResponse { Items = [], LastEvaluatedKey = _faker.ItemKey() }
                : new ScanResponse { Items = [item] });

        var items = await _client.ScanAsync(_faker.TableName()).ToListAsync();

        Assert.Equal([item], items);
        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task ScanAsync_EnumeratedTwice_StartsFromTheBeginningEachTime()
    {
        var first = _faker.Item();
        var second = _faker.Item();
        var lastKey = _faker.ItemKey();
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ReturnsAsync((ScanRequest request, CancellationToken _) => request.ExclusiveStartKey is { Count: > 0 }
                ? new ScanResponse { Items = [second] }
                : new ScanResponse { Items = [first], LastEvaluatedKey = lastKey });
        var scan = _client.ScanAsync(_faker.TableName());

        Assert.Equal([first, second], await scan.ToListAsync());
        Assert.Equal([first, second], await scan.ToListAsync());
    }

    [Fact]
    public async Task ScanAsync_Options_SendsThemOnTheRequest()
    {
        var table = _faker.TableName();
        ScanRequest? sent = null;
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .Callback((ScanRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ScanResponse());
        var options = new DynamoDBScanOptions
        {
            IndexName = "by-status",
            FilterExpression = "#status = :status",
            ProjectionExpression = "pk, sk",
            ExpressionAttributeNames = new Dictionary<string, string> { ["#status"] = "status" },
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>
            {
                [":status"] = new AttributeValue { S = "SHIPPED" },
            },
            ConsistentRead = true,
            Limit = 10,
            Segment = 2,
            TotalSegments = 4,
        };

        await _client.ScanAsync(table, options).ToListAsync();

        Assert.NotNull(sent);
        Assert.Equal(table, sent.TableName);
        Assert.Equal("by-status", sent.IndexName);
        Assert.Equal("#status = :status", sent.FilterExpression);
        Assert.Equal("pk, sk", sent.ProjectionExpression);
        Assert.Equal("status", sent.ExpressionAttributeNames["#status"]);
        Assert.Equal("SHIPPED", sent.ExpressionAttributeValues[":status"].S);
        Assert.True(sent.ConsistentRead);
        Assert.Equal(10, sent.Limit);
        Assert.Equal(2, sent.Segment);
        Assert.Equal(4, sent.TotalSegments);
    }

    [Fact]
    public async Task ScanPageAsync_LastPage_ReturnsItemsAndNoKey()
    {
        var item = _faker.Item();
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ReturnsAsync(new ScanResponse { Items = [item], LastEvaluatedKey = [] });

        var page = await _client.ScanPageAsync(_faker.TableName());

        Assert.Equal([item], page.Items);
        Assert.Null(page.LastEvaluatedKey);
    }

    [Fact]
    public async Task ScanPageAsync_ExclusiveStartKey_ContinuesFromItAndReturnsTheNextKey()
    {
        var start = _faker.ItemKey();
        var next = _faker.ItemKey();
        ScanRequest? sent = null;
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .Callback((ScanRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ScanResponse { Items = [], LastEvaluatedKey = next });

        var page = await _client.ScanPageAsync(_faker.TableName(),
            new DynamoDBScanOptions { ExclusiveStartKey = start });

        Assert.Equal(start, sent!.ExclusiveStartKey);
        Assert.Equal(next, page.LastEvaluatedKey);
    }

    [Fact]
    public async Task ScanPageAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ThrowsAsync(new ResourceNotFoundException("Requested resource not found")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ResourceNotFoundException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.ScanPageAsync(_faker.TableName()));

        Assert.Equal("ResourceNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task ScanAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Throughput exceeded")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ProvisionedThroughputExceededException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.ScanAsync(_faker.TableName()).ToListAsync().AsTask());

        Assert.Equal("ProvisionedThroughputExceededException", error.ErrorCode);
    }

    [Fact]
    public async Task ScanPageAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ScanPageAsync(_faker.TableName(), cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task ScanAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ScanAsync(_faker.TableName(), cancellationToken: cancellation.Token).ToListAsync().AsTask());
    }

    [Theory]
    [InlineData(0, null, null)]
    [InlineData(null, 1, null)]
    [InlineData(null, null, 4)]
    [InlineData(null, 4, 4)]
    [InlineData(null, -1, 4)]
    [InlineData(null, 0, 1_000_001)]
    public void ScanAsync_InvalidLimitOrSegments_ThrowsBeforeEnumeration(int? limit, int? segment, int? total) =>
        Assert.Throws<ArgumentException>(() => _client.ScanAsync(_faker.TableName(),
            new DynamoDBScanOptions { Limit = limit, Segment = segment, TotalSegments = total }));

    [Fact]
    public void ScanAsync_BlankTable_ThrowsBeforeEnumeration() =>
        Assert.Throws<ArgumentException>(() => _client.ScanAsync(" "));

    [Fact]
    public async Task ScanPageAsync_InvalidSegments_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ScanPageAsync(_faker.TableName(),
            new DynamoDBScanOptions { Segment = 1 }));

    [Fact]
    public async Task ScanPageAsync_SelectCount_SendsItAndReturnsTheCounts()
    {
        ScanRequest? sent = null;
        _sdk.Setup(s => s.ScanAsync(It.IsAny<ScanRequest>(), CancellationToken.None))
            .Callback((ScanRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ScanResponse { Count = 7, ScannedCount = 40 });

        var page = await _client.ScanPageAsync(_faker.TableName(), new DynamoDBScanOptions { Select = Select.COUNT });

        Assert.Equal(Select.COUNT, sent!.Select);
        Assert.Empty(page.Items);
        Assert.Equal(7, page.Count);
        Assert.Equal(40, page.ScannedCount);
    }
}
