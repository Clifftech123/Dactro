using System.Globalization;
using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientVectorsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4008);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientVectorsTests() => _client = new DynamoDBItemClient(_sdk.Object);

    private List<AttributeValue> Vector(int length) =>
        Enumerable.Range(0, length)
            .Select(_ => new AttributeValue { N = _faker.Random.Double().ToString("F4", CultureInfo.InvariantCulture) })
            .ToList();

    [Fact]
    public async Task SearchVectorsAsync_Matches_SendsTheSearchAndReturnsItemsWithScores()
    {
        var table = _faker.TableName();
        var vector = Vector(3);
        var near = _faker.Item();
        var far = _faker.Item();
        SearchVectorsRequest? sent = null;
        _sdk.Setup(s => s.SearchVectorsAsync(It.IsAny<SearchVectorsRequest>(), CancellationToken.None))
            .Callback((SearchVectorsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new SearchVectorsResponse
            {
                SearchResults =
                [
                    new SearchResultItem { Item = near, Score = 0.12 },
                    new SearchResultItem { Item = far, Score = 0.87 },
                ],
            });

        var matches = await _client.SearchVectorsAsync(table, "by-embedding", vector, 2,
            new DynamoDBVectorSearchOptions
            {
                SearchConditionExpression = "#status = :status",
                ProjectionExpression = "pk, sk",
                ExpressionAttributeNames = new Dictionary<string, string> { ["#status"] = "status" },
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    [":status"] = new AttributeValue { S = "SHIPPED" },
                },
            });

        Assert.NotNull(sent);
        Assert.Equal(table, sent.TableName);
        Assert.Equal("by-embedding", sent.IndexName);
        Assert.Equal(vector, sent.SearchVector);
        Assert.Equal(2, sent.TopK);
        Assert.Equal("#status = :status", sent.SearchConditionExpression);
        Assert.Equal("pk, sk", sent.ProjectionExpression);
        Assert.Equal("status", sent.ExpressionAttributeNames["#status"]);
        Assert.Equal("SHIPPED", sent.ExpressionAttributeValues[":status"].S);
        Assert.Equal([new DynamoDBVectorMatch(near, 0.12), new DynamoDBVectorMatch(far, 0.87)], matches,
            (a, b) => a.Item == b.Item && a.Score == b.Score);
    }

    [Fact]
    public async Task SearchVectorsAsync_NoResults_ReturnsEmpty()
    {
        _sdk.Setup(s => s.SearchVectorsAsync(It.IsAny<SearchVectorsRequest>(), CancellationToken.None))
            .ReturnsAsync(new SearchVectorsResponse());

        Assert.Empty(await _client.SearchVectorsAsync(_faker.TableName(), "by-embedding", Vector(3), 5));
    }

    [Fact]
    public async Task SearchVectorsAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.SearchVectorsAsync(It.IsAny<SearchVectorsRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Vector dimension mismatch")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ValidationException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.SearchVectorsAsync(_faker.TableName(), "by-embedding", Vector(3), 5));

        Assert.Equal("ValidationException", error.ErrorCode);
    }

    [Fact]
    public async Task SearchVectorsAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.SearchVectorsAsync(_faker.TableName(),
            "by-embedding", Vector(3), 5, cancellationToken: cancellation.Token));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task SearchVectorsAsync_TopKOutOfRange_ThrowsArgumentOutOfRangeException(int topK) =>
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _client.SearchVectorsAsync(_faker.TableName(), "by-embedding", Vector(3), topK));

    [Theory]
    [InlineData(0)]
    [InlineData(4097)]
    public async Task SearchVectorsAsync_VectorLengthOutOfRange_ThrowsArgumentException(int length) =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SearchVectorsAsync(_faker.TableName(), "by-embedding", Vector(length), 5));

    [Fact]
    public async Task SearchVectorsAsync_BlankIndex_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SearchVectorsAsync(_faker.TableName(), " ", Vector(3), 5));

    [Fact]
    public async Task SearchVectorsAsync_NullVector_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _client.SearchVectorsAsync(_faker.TableName(), "by-embedding", null!, 5));
}
