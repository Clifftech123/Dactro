using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientQueriesTests
{
    private const string KeyCondition = "pk = :customer";

    private readonly Faker _faker = FakerExtensions.Seeded(4002);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientQueriesTests() => _client = new DynamoDBItemClient(_sdk.Object);

    [Fact]
    public async Task QueryAsync_ThreePages_StreamsEveryItemAndContinuesFromEachLastKey()
    {
        var items = Enumerable.Range(1, 5).Select(_ => _faker.Item()).ToList();
        var startKeys = new List<Dictionary<string, AttributeValue>?>();
        var pages = new Queue<QueryResponse>([
            new QueryResponse { Items = items[..2], LastEvaluatedKey = KeyOf(items[1]) },
            new QueryResponse { Items = items[2..4], LastEvaluatedKey = KeyOf(items[3]) },
            new QueryResponse { Items = items[4..] },
        ]);
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ReturnsAsync((QueryRequest request, CancellationToken _) =>
            {
                startKeys.Add(request.ExclusiveStartKey is null ? null : new(request.ExclusiveStartKey));
                return pages.Dequeue();
            });

        var result = await _client.QueryAsync(_faker.TableName(), KeyCondition).ToListAsync();

        Assert.Equal(items, result);
        Assert.Equal([null, KeyOf(items[1]), KeyOf(items[3])], startKeys);
    }

    [Fact]
    public async Task QueryAsync_FilteredPageIsEmptyButHasALastKey_ReadsTheNextPage()
    {
        var item = _faker.Item();
        var pages = new Queue<QueryResponse>([
            new QueryResponse { Items = [], LastEvaluatedKey = _faker.ItemKey() },
            new QueryResponse { Items = [item] },
        ]);
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ReturnsAsync(() => pages.Dequeue());

        var result = await _client.QueryAsync(_faker.TableName(), KeyCondition,
            new DynamoDBQueryOptions { FilterExpression = "#s = :shipped" }).ToListAsync();

        Assert.Equal([item], result);
        _sdk.Verify(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None), Times.Exactly(2));
    }

    [Fact]
    public async Task QueryAsync_EnumeratedTwice_StartsFromTheBeginningEachTime()
    {
        var items = new List<Dictionary<string, AttributeValue>> { _faker.Item(), _faker.Item() };
        var startKeys = new List<Dictionary<string, AttributeValue>?>();
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ReturnsAsync((QueryRequest request, CancellationToken _) =>
            {
                startKeys.Add(request.ExclusiveStartKey is null ? null : new(request.ExclusiveStartKey));
                return request.ExclusiveStartKey is null
                    ? new QueryResponse { Items = items[..1], LastEvaluatedKey = KeyOf(items[0]) }
                    : new QueryResponse { Items = items[1..] };
            });
        var query = _client.QueryAsync(_faker.TableName(), KeyCondition);

        var first = await query.ToListAsync();
        var second = await query.ToListAsync();

        Assert.Equal(items, first);
        Assert.Equal(items, second);
        Assert.Equal([null, KeyOf(items[0]), null, KeyOf(items[0])], startKeys);
    }

    [Fact]
    public async Task QueryAsync_TableMissing_ThrowsAwsServiceExceptionOnEnumeration()
    {
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ThrowsAsync(new ResourceNotFoundException("Requested resource not found")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ResourceNotFoundException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(async () =>
            await _client.QueryAsync(_faker.TableName(), KeyCondition).ToListAsync());

        Assert.Equal("ResourceNotFoundException", error.ErrorCode);
    }

    [Fact]
    public void QueryAsync_BlankKeyCondition_ThrowsBeforeEnumerating()
    {
        Assert.Throws<ArgumentException>(() => _client.QueryAsync(_faker.TableName(), " "));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QueryAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in _client.QueryAsync(_faker.TableName(), KeyCondition, null,
                               new CancellationToken(true)))
            {
            }
        });

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QueryPageAsync_Options_SendsThemToAws()
    {
        var table = _faker.TableName();
        var startKey = _faker.ItemKey();
        QueryRequest? sent = null;
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .Callback<QueryRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new QueryResponse { Items = [] });

        await _client.QueryPageAsync(table, "pk = :customer AND begins_with(sk, :prefix)", new DynamoDBQueryOptions
        {
            IndexName = "by-date",
            FilterExpression = "#s = :shipped",
            ProjectionExpression = "pk, sk, #s",
            ExpressionAttributeNames = new() { ["#s"] = "status" },
            ExpressionAttributeValues = new() { [":customer"] = new AttributeValue { S = "CUSTOMER#1" } },
            ScanIndexForward = false,
            ConsistentRead = true,
            Limit = 20,
            ExclusiveStartKey = startKey,
        });

        Assert.Equal(table, sent!.TableName);
        Assert.Equal("pk = :customer AND begins_with(sk, :prefix)", sent.KeyConditionExpression);
        Assert.Equal("by-date", sent.IndexName);
        Assert.Equal("#s = :shipped", sent.FilterExpression);
        Assert.Equal("pk, sk, #s", sent.ProjectionExpression);
        Assert.Equal("status", sent.ExpressionAttributeNames["#s"]);
        Assert.Equal("CUSTOMER#1", sent.ExpressionAttributeValues[":customer"].S);
        Assert.False(sent.ScanIndexForward);
        Assert.True(sent.ConsistentRead);
        Assert.Equal(20, sent.Limit);
        Assert.Equal(startKey, sent.ExclusiveStartKey);
    }

    [Fact]
    public async Task QueryPageAsync_NoOptions_ReadsAscendingFromTheStart()
    {
        QueryRequest? sent = null;
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .Callback<QueryRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new QueryResponse { Items = [] });

        await _client.QueryPageAsync(_faker.TableName(), KeyCondition);

        Assert.True(sent!.ScanIndexForward);
        Assert.Null(sent.ExclusiveStartKey);
        Assert.Null(sent.Limit);
        Assert.Null(sent.IndexName);
    }

    [Fact]
    public async Task QueryPageAsync_MorePagesFollow_ReturnsItemsAndTheKeyToContinueFrom()
    {
        var items = new List<Dictionary<string, AttributeValue>> { _faker.Item(), _faker.Item() };
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ReturnsAsync(new QueryResponse { Items = items, LastEvaluatedKey = KeyOf(items[1]) });

        var page = await _client.QueryPageAsync(_faker.TableName(), KeyCondition,
            new DynamoDBQueryOptions { Limit = 2 });

        Assert.Equal(items, page.Items);
        Assert.Equal(KeyOf(items[1]), page.LastEvaluatedKey);
    }

    [Fact]
    public async Task QueryPageAsync_LastPage_ReturnsNoKey()
    {
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ReturnsAsync(new QueryResponse { Items = [_faker.Item()], LastEvaluatedKey = [] });

        var page = await _client.QueryPageAsync(_faker.TableName(), KeyCondition);

        Assert.Null(page.LastEvaluatedKey);
    }

    [Fact]
    public async Task QueryPageAsync_ConsistentReadOnAGlobalIndex_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Consistent reads are not supported on global secondary indexes")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ValidationException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.QueryPageAsync(_faker.TableName(), KeyCondition,
                new DynamoDBQueryOptions { IndexName = "by-date", ConsistentRead = true }));

        Assert.Equal("ValidationException", error.ErrorCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task QueryPageAsync_LimitBelowOne_ThrowsArgumentException(int limit)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.QueryPageAsync(_faker.TableName(), KeyCondition, new DynamoDBQueryOptions { Limit = limit }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task QueryPageAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.QueryPageAsync(_faker.TableName(), KeyCondition, null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    private static Dictionary<string, AttributeValue> KeyOf(Dictionary<string, AttributeValue> item) =>
        new() { ["pk"] = item["pk"], ["sk"] = item["sk"] };

    [Fact]
    public async Task QueryPageAsync_SelectCount_SendsItAndReturnsTheCounts()
    {
        QueryRequest? sent = null;
        _sdk.Setup(s => s.QueryAsync(It.IsAny<QueryRequest>(), CancellationToken.None))
            .Callback((QueryRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new QueryResponse { Count = 3, ScannedCount = 5 });

        var page = await _client.QueryPageAsync(_faker.TableName(), KeyCondition,
            new DynamoDBQueryOptions { Select = Select.COUNT });

        Assert.Equal(Select.COUNT, sent!.Select);
        Assert.Equal(3, page.Count);
        Assert.Equal(5, page.ScannedCount);
    }
}
