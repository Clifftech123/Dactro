using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientBatchesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4003);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly RecordingTimeProvider _clock = new();
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientBatchesTests()
    {
        _sdk.Setup(s => s.Config).Returns(new AmazonDynamoDBConfig { MaxErrorRetry = 2 });
        _client = new DynamoDBItemClient(_sdk.Object, _clock);
    }

    [Fact]
    public async Task PutManyAsync_60Items_SendsBatchesOf25()
    {
        var table = _faker.TableName();
        var items = Enumerable.Range(0, 60).Select(_ => _faker.Item()).ToList();
        var batches = new List<List<WriteRequest>>();
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ReturnsAsync((BatchWriteItemRequest request, CancellationToken _) =>
            {
                batches.Add(request.RequestItems[table]);
                return new BatchWriteItemResponse();
            });

        var result = await _client.PutManyAsync(table, items);

        Assert.Equal([25, 25, 10], batches.Select(batch => batch.Count));
        Assert.Equal(items, batches.SelectMany(batch => batch).Select(write => write.PutRequest.Item));
        Assert.Empty(result.UnprocessedItems);
        Assert.Empty(_clock.Waits);
    }

    [Fact]
    public async Task PutManyAsync_SomeItemsUnprocessed_SendsOnlyThoseAgainAfterAWait()
    {
        var table = _faker.TableName();
        var items = Enumerable.Range(0, 3).Select(_ => _faker.Item()).ToList();
        var sent = new List<List<Dictionary<string, AttributeValue>>>();
        var responses = new Queue<Func<BatchWriteItemRequest, BatchWriteItemResponse>>([
            request => new BatchWriteItemResponse
            {
                UnprocessedItems = new() { [table] = request.RequestItems[table].Skip(1).ToList() },
            },
            _ => new BatchWriteItemResponse { UnprocessedItems = [] },
        ]);
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ReturnsAsync((BatchWriteItemRequest request, CancellationToken _) =>
            {
                sent.Add(request.RequestItems[table].Select(write => write.PutRequest.Item).ToList());
                return responses.Dequeue()(request);
            });

        var result = await _client.PutManyAsync(table, items);

        Assert.Equal(2, sent.Count);
        Assert.Equal(items[1..], sent[1]);
        Assert.Empty(result.UnprocessedItems);
        var wait = Assert.Single(_clock.Waits);
        Assert.InRange(wait, TimeSpan.Zero, TimeSpan.FromMilliseconds(50));
    }

    [Fact]
    public async Task PutManyAsync_StillUnprocessedAfterEveryRetry_ReturnsThem()
    {
        var table = _faker.TableName();
        var items = Enumerable.Range(0, 2).Select(_ => _faker.Item()).ToList();
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ReturnsAsync((BatchWriteItemRequest request, CancellationToken _) => new BatchWriteItemResponse
            {
                UnprocessedItems = new() { [table] = request.RequestItems[table].TakeLast(1).ToList() },
            });

        var result = await _client.PutManyAsync(table, items);

        // One attempt and two retries, as MaxErrorRetry = 2 sets.
        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None),
            Times.Exactly(3));
        Assert.Equal([items[1]], result.UnprocessedItems);
        Assert.Equal(2, _clock.Waits.Count);
        Assert.InRange(_clock.Waits[1], TimeSpan.Zero, TimeSpan.FromMilliseconds(100));
    }

    [Fact]
    public async Task PutManyAsync_RetriesOff_ReturnsUnprocessedItemsWithoutWaiting()
    {
        var table = _faker.TableName();
        var item = _faker.Item();
        _sdk.Setup(s => s.Config).Returns(new AmazonDynamoDBConfig { MaxErrorRetry = 0 });
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ReturnsAsync((BatchWriteItemRequest request, CancellationToken _) => new BatchWriteItemResponse
            {
                UnprocessedItems = new() { [table] = request.RequestItems[table] },
            });

        var result = await _client.PutManyAsync(table, [item]);

        Assert.Equal([item], result.UnprocessedItems);
        Assert.Empty(_clock.Waits);
    }

    [Fact]
    public async Task PutManyAsync_AwsError_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Provided list of item keys contains duplicates")
            {
                StatusCode = System.Net.HttpStatusCode.BadRequest,
                ErrorCode = "ValidationException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.PutManyAsync(_faker.TableName(), [_faker.Item()]));

        Assert.Equal("ValidationException", error.ErrorCode);
    }

    [Fact]
    public async Task PutManyAsync_NoItems_SendsNothing()
    {
        var result = await _client.PutManyAsync(_faker.TableName(), []);

        Assert.Empty(result.UnprocessedItems);
        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PutManyAsync_EmptyItem_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.PutManyAsync(_faker.TableName(), [_faker.Item(), new Dictionary<string, AttributeValue>()]));

        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task PutManyAsync_NullItems_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.PutManyAsync(_faker.TableName(), null!));
    }

    [Fact]
    public async Task PutManyAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.PutManyAsync(_faker.TableName(), [_faker.Item()], new CancellationToken(true)));

        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteManyAsync_Keys_SendsADeleteForEachKey()
    {
        var table = _faker.TableName();
        var keys = Enumerable.Range(0, 3).Select(_ => _faker.ItemKey()).ToList();
        List<WriteRequest>? sent = null;
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .Callback<BatchWriteItemRequest, CancellationToken>((request, _) => sent = request.RequestItems[table])
            .ReturnsAsync(new BatchWriteItemResponse());

        var result = await _client.DeleteManyAsync(table, keys);

        Assert.Equal(keys, sent!.Select(write => write.DeleteRequest.Key));
        Assert.All(sent!, write => Assert.Null(write.PutRequest));
        Assert.Empty(result.UnprocessedItems);
    }

    [Fact]
    public async Task DeleteManyAsync_KeysUnprocessed_ReturnsTheKeys()
    {
        var table = _faker.TableName();
        var key = _faker.ItemKey();
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ReturnsAsync((BatchWriteItemRequest request, CancellationToken _) => new BatchWriteItemResponse
            {
                UnprocessedItems = new() { [table] = request.RequestItems[table] },
            });

        var result = await _client.DeleteManyAsync(table, [key]);

        Assert.Equal([key], result.UnprocessedItems);
    }

    [Fact]
    public async Task DeleteManyAsync_KeyWithThreeAttributes_ThrowsArgumentException()
    {
        var key = _faker.ItemKey();
        key["status"] = new AttributeValue { S = "PLACED" };

        await Assert.ThrowsAsync<ArgumentException>(() => _client.DeleteManyAsync(_faker.TableName(), [key]));

        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteManyAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("not authorized to perform: dynamodb:BatchWriteItem")
            {
                StatusCode = System.Net.HttpStatusCode.BadRequest,
                ErrorCode = "AccessDeniedException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteManyAsync(_faker.TableName(), [_faker.ItemKey()]));

        Assert.Equal("AccessDeniedException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteManyAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DeleteManyAsync(_faker.TableName(), [_faker.ItemKey()], new CancellationToken(true)));

        _sdk.Verify(s => s.BatchWriteItemAsync(It.IsAny<BatchWriteItemRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteManyAsync_BlankTable_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.DeleteManyAsync("", [_faker.ItemKey()]));
    }
}
