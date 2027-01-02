using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientTransactionsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4006);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientTransactionsTests() => _client = new DynamoDBItemClient(_sdk.Object);

    private TransactWriteItem PutAction() =>
        new() { Put = new Put { TableName = _faker.TableName(), Item = _faker.Item() } };

    private TransactGetItem GetAction() =>
        new() { Get = new Get { TableName = _faker.TableName(), Key = _faker.ItemKey() } };

    [Fact]
    public async Task TransactWriteAsync_ActionsAndToken_SendsThemAsOneTransaction()
    {
        var actions = new List<TransactWriteItem>
        {
            PutAction(),
            new() { Delete = new Delete { TableName = _faker.TableName(), Key = _faker.ItemKey() } },
            new()
            {
                ConditionCheck = new ConditionCheck
                {
                    TableName = _faker.TableName(),
                    Key = _faker.ItemKey(),
                    ConditionExpression = "attribute_exists(pk)",
                },
            },
        };
        TransactWriteItemsRequest? sent = null;
        _sdk.Setup(s => s.TransactWriteItemsAsync(It.IsAny<TransactWriteItemsRequest>(), CancellationToken.None))
            .Callback((TransactWriteItemsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new TransactWriteItemsResponse());

        await _client.TransactWriteAsync(actions, "order-42-checkout");

        Assert.NotNull(sent);
        Assert.Equal(actions, sent.TransactItems);
        Assert.Equal("order-42-checkout", sent.ClientRequestToken);
    }

    [Fact]
    public async Task TransactWriteAsync_Cancelled_ThrowsAwsServiceExceptionWithTheSdkExceptionInside()
    {
        var cancelled = new TransactionCanceledException("Transaction cancelled")
        {
            StatusCode = HttpStatusCode.BadRequest,
            ErrorCode = "TransactionCanceledException",
            CancellationReasons = [new CancellationReason { Code = "ConditionalCheckFailed" }],
        };
        _sdk.Setup(s => s.TransactWriteItemsAsync(It.IsAny<TransactWriteItemsRequest>(), CancellationToken.None))
            .ThrowsAsync(cancelled);

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.TransactWriteAsync([PutAction()]));

        Assert.Equal("TransactionCanceledException", error.ErrorCode);
        var inner = Assert.IsType<TransactionCanceledException>(error.InnerException);
        Assert.Equal("ConditionalCheckFailed", Assert.Single(inner.CancellationReasons).Code);
    }

    [Fact]
    public async Task TransactWriteAsync_CancelledToken_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.TransactWriteAsync([PutAction()], cancellationToken: cancellation.Token));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task TransactWriteAsync_NotOneTo100Actions_ThrowsArgumentException(int count) =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.TransactWriteAsync(Enumerable.Range(0, count).Select(_ => PutAction()).ToList()));

    [Fact]
    public async Task TransactWriteAsync_ActionWithTwoKinds_ThrowsArgumentException()
    {
        var action = PutAction();
        action.Delete = new Delete { TableName = _faker.TableName(), Key = _faker.ItemKey() };

        await Assert.ThrowsAsync<ArgumentException>(() => _client.TransactWriteAsync([action]));
    }

    [Fact]
    public async Task TransactWriteAsync_ActionWithNoKind_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.TransactWriteAsync([new TransactWriteItem()]));

    [Fact]
    public async Task TransactWriteAsync_TokenLongerThan36_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.TransactWriteAsync([PutAction()], new string('a', 37)));

    [Fact]
    public async Task TransactWriteAsync_NullActions_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.TransactWriteAsync(null!));

    [Fact]
    public async Task TransactGetAsync_SomeKeysMissing_ReturnsItemsInOrderWithNulls()
    {
        var found = _faker.Item();
        var reads = new List<TransactGetItem> { GetAction(), GetAction() };
        TransactGetItemsRequest? sent = null;
        _sdk.Setup(s => s.TransactGetItemsAsync(It.IsAny<TransactGetItemsRequest>(), CancellationToken.None))
            .Callback((TransactGetItemsRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new TransactGetItemsResponse
            {
                Responses = [new ItemResponse(), new ItemResponse { Item = found }],
            });

        var items = await _client.TransactGetAsync(reads);

        Assert.Equal(reads, sent!.TransactItems);
        Assert.Equal(2, items.Count);
        Assert.Null(items[0]);
        Assert.Equal(found, items[1]);
    }

    [Fact]
    public async Task TransactGetAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.TransactGetItemsAsync(It.IsAny<TransactGetItemsRequest>(), CancellationToken.None))
            .ThrowsAsync(new TransactionCanceledException("Transaction cancelled")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "TransactionCanceledException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.TransactGetAsync([GetAction()]));

        Assert.Equal("TransactionCanceledException", error.ErrorCode);
    }

    [Fact]
    public async Task TransactGetAsync_CancelledToken_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.TransactGetAsync([GetAction()], cancellation.Token));
    }

    [Fact]
    public async Task TransactGetAsync_ReadWithoutGet_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.TransactGetAsync([new TransactGetItem()]));

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task TransactGetAsync_NotOneTo100Reads_ThrowsArgumentException(int count) =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.TransactGetAsync(Enumerable.Range(0, count).Select(_ => GetAction()).ToList()));
}
