using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientStatementsTests
{
    private const string Select = "SELECT * FROM \"orders\" WHERE pk = ?";

    private readonly Faker _faker = FakerExtensions.Seeded(4007);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientStatementsTests() => _client = new DynamoDBItemClient(_sdk.Object);

    [Fact]
    public async Task ExecuteStatementAsync_ParametersAndOptions_SendsThemAndReturnsThePage()
    {
        var item = _faker.Item();
        var parameter = new AttributeValue { S = "CUSTOMER#1" };
        ExecuteStatementRequest? sent = null;
        _sdk.Setup(s => s.ExecuteStatementAsync(It.IsAny<ExecuteStatementRequest>(), CancellationToken.None))
            .Callback((ExecuteStatementRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ExecuteStatementResponse { Items = [item], NextToken = "page-2" });

        var page = await _client.ExecuteStatementAsync(Select, [parameter],
            new DynamoDBStatementOptions { ConsistentRead = true, Limit = 5, NextToken = "page-1" });

        Assert.NotNull(sent);
        Assert.Equal(Select, sent.Statement);
        Assert.Same(parameter, Assert.Single(sent.Parameters));
        Assert.True(sent.ConsistentRead);
        Assert.Equal(5, sent.Limit);
        Assert.Equal("page-1", sent.NextToken);
        Assert.Equal([item], page.Items);
        Assert.Equal("page-2", page.NextToken);
    }

    [Fact]
    public async Task ExecuteStatementAsync_NoParametersAndLastPage_SendsNoParametersAndReturnsNoToken()
    {
        ExecuteStatementRequest? sent = null;
        _sdk.Setup(s => s.ExecuteStatementAsync(It.IsAny<ExecuteStatementRequest>(), CancellationToken.None))
            .Callback((ExecuteStatementRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ExecuteStatementResponse());

        var page = await _client.ExecuteStatementAsync("SELECT * FROM \"orders\"", []);

        Assert.Null(sent!.Parameters);
        Assert.Empty(page.Items);
        Assert.Null(page.NextToken);
    }

    [Fact]
    public async Task ExecuteStatementAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ExecuteStatementAsync(It.IsAny<ExecuteStatementRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Statement wasn't well formed")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ValidationException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.ExecuteStatementAsync(Select));

        Assert.Equal("ValidationException", error.ErrorCode);
    }

    [Fact]
    public async Task ExecuteStatementAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ExecuteStatementAsync(Select, cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task ExecuteStatementAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ExecuteStatementAsync(" "));

    [Fact]
    public async Task ExecuteStatementAsync_LongerThan8192_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ExecuteStatementAsync(new string('a', 8193)));

    [Fact]
    public async Task ExecuteStatementAsync_LimitBelowOne_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.ExecuteStatementAsync(Select, options: new DynamoDBStatementOptions { Limit = 0 }));

    [Fact]
    public async Task ExecuteStatementsAsync_30Statements_SendsBatchesOf25AndReturnsEveryResponse()
    {
        var statements = Enumerable.Range(0, 30)
            .Select(i => new BatchStatementRequest { Statement = $"{Select} -- {i}" }).ToList();
        var batches = new List<int>();
        _sdk.Setup(s => s.BatchExecuteStatementAsync(It.IsAny<BatchExecuteStatementRequest>(),
                CancellationToken.None))
            .ReturnsAsync((BatchExecuteStatementRequest request, CancellationToken _) =>
            {
                batches.Add(request.Statements.Count);
                return new BatchExecuteStatementResponse
                {
                    Responses = request.Statements.Select(_ => new BatchStatementResponse()).ToList(),
                };
            });

        var responses = await _client.ExecuteStatementsAsync(statements);

        Assert.Equal([25, 5], batches);
        Assert.Equal(30, responses.Count);
    }

    [Fact]
    public async Task ExecuteStatementsAsync_OneStatementFails_ReturnsItsError()
    {
        _sdk.Setup(s => s.BatchExecuteStatementAsync(It.IsAny<BatchExecuteStatementRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new BatchExecuteStatementResponse
            {
                Responses =
                [
                    new BatchStatementResponse { Item = _faker.Item() },
                    new BatchStatementResponse
                    {
                        Error = new BatchStatementError { Code = BatchStatementErrorCodeEnum.ConditionalCheckFailed },
                    },
                ],
            });

        var responses = await _client.ExecuteStatementsAsync([
            new BatchStatementRequest { Statement = Select },
            new BatchStatementRequest { Statement = Select },
        ]);

        Assert.Null(responses[0].Error);
        Assert.Equal(BatchStatementErrorCodeEnum.ConditionalCheckFailed, responses[1].Error.Code);
    }

    [Fact]
    public async Task ExecuteStatementsAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.BatchExecuteStatementAsync(It.IsAny<BatchExecuteStatementRequest>(),
                CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("Internal error")
            {
                StatusCode = HttpStatusCode.InternalServerError,
                ErrorCode = "InternalServerError",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.ExecuteStatementsAsync([new BatchStatementRequest { Statement = Select }]));

        Assert.Equal("InternalServerError", error.ErrorCode);
    }

    [Fact]
    public async Task ExecuteStatementsAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ExecuteStatementsAsync([new BatchStatementRequest { Statement = Select }], cancellation.Token));
    }

    [Fact]
    public async Task ExecuteStatementsAsync_BlankStatement_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.ExecuteStatementsAsync([new BatchStatementRequest { Statement = " " }]));

    [Fact]
    public async Task ExecuteStatementsAsync_NullStatement_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.ExecuteStatementsAsync([null!]));

    [Fact]
    public async Task ExecuteTransactionAsync_Statements_SendsThemAndReturnsItemsInOrder()
    {
        var found = _faker.Item();
        var statements = new List<ParameterizedStatement>
        {
            new() { Statement = Select, Parameters = [new AttributeValue { S = "CUSTOMER#1" }] },
            new() { Statement = Select, Parameters = [new AttributeValue { S = "CUSTOMER#2" }] },
        };
        ExecuteTransactionRequest? sent = null;
        _sdk.Setup(s => s.ExecuteTransactionAsync(It.IsAny<ExecuteTransactionRequest>(), CancellationToken.None))
            .Callback((ExecuteTransactionRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new ExecuteTransactionResponse
            {
                Responses = [new ItemResponse { Item = found }, new ItemResponse()],
            });

        var items = await _client.ExecuteTransactionAsync(statements, "reorder-7");

        Assert.Equal(statements, sent!.TransactStatements);
        Assert.Equal("reorder-7", sent.ClientRequestToken);
        Assert.Equal(found, items[0]);
        Assert.Null(items[1]);
    }

    [Fact]
    public async Task ExecuteTransactionAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ExecuteTransactionAsync(It.IsAny<ExecuteTransactionRequest>(), CancellationToken.None))
            .ThrowsAsync(new TransactionCanceledException("Transaction cancelled")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "TransactionCanceledException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.ExecuteTransactionAsync([new ParameterizedStatement { Statement = Select }]));

        Assert.Equal("TransactionCanceledException", error.ErrorCode);
    }

    [Fact]
    public async Task ExecuteTransactionAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ExecuteTransactionAsync([new ParameterizedStatement { Statement = Select }],
                cancellationToken: cancellation.Token));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task ExecuteTransactionAsync_NotOneTo100Statements_ThrowsArgumentException(int count) =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ExecuteTransactionAsync(
            Enumerable.Range(0, count).Select(_ => new ParameterizedStatement { Statement = Select }).ToList()));

    [Fact]
    public async Task ExecuteTransactionAsync_TokenLongerThan36_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ExecuteTransactionAsync(
            [new ParameterizedStatement { Statement = Select }], new string('a', 37)));
}
