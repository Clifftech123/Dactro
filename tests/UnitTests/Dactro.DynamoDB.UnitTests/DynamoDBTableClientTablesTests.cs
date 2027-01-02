using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBTableClientTablesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4101);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBTableClient _client;

    public DynamoDBTableClientTablesTests() => _client = new DynamoDBTableClient(_sdk.Object);

    private CreateTableRequest NewTable() => new()
    {
        TableName = _faker.TableName(),
        KeySchema = [new KeySchemaElement("pk", KeyType.HASH), new KeySchemaElement("sk", KeyType.RANGE)],
        AttributeDefinitions =
        [
            new AttributeDefinition("pk", ScalarAttributeType.S),
            new AttributeDefinition("sk", ScalarAttributeType.S),
        ],
        BillingMode = BillingMode.PAY_PER_REQUEST,
    };

    [Fact]
    public async Task CreateAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = NewTable();
        var description = new TableDescription { TableName = request.TableName, TableStatus = TableStatus.CREATING };
        _sdk.Setup(s => s.CreateTableAsync(request, CancellationToken.None))
            .ReturnsAsync(new CreateTableResponse { TableDescription = description });

        Assert.Same(description, await _client.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_NameInUse_ThrowsAwsServiceException()
    {
        var request = NewTable();
        _sdk.Setup(s => s.CreateTableAsync(request, CancellationToken.None))
            .ThrowsAsync(new ResourceInUseException("Table already exists") { ErrorCode = "ResourceInUseException" });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.CreateAsync(request));

        Assert.Equal("ResourceInUseException", error.ErrorCode);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("orders table")]
    [InlineData("orders/2026")]
    public async Task CreateAsync_InvalidName_ThrowsArgumentException(string name)
    {
        var request = NewTable();
        request.TableName = name;

        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_NoKeySchema_ThrowsArgumentException()
    {
        var request = NewTable();
        request.KeySchema = [];

        await Assert.ThrowsAsync<ArgumentException>(() => _client.CreateAsync(request));
    }

    [Fact]
    public async Task CreateAsync_Null_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.CreateAsync(null!));

    [Fact]
    public async Task CreateAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.CreateAsync(NewTable(), cancellation.Token));
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_NewTable_ReturnsTrue()
    {
        var request = NewTable();
        _sdk.Setup(s => s.CreateTableAsync(request, CancellationToken.None)).ReturnsAsync(new CreateTableResponse());

        Assert.True(await _client.CreateIfNotExistsAsync(request));
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_NameInUse_ReturnsFalse()
    {
        var request = NewTable();
        _sdk.Setup(s => s.CreateTableAsync(request, CancellationToken.None))
            .ThrowsAsync(new ResourceInUseException("Table already exists") { ErrorCode = "ResourceInUseException" });

        Assert.False(await _client.CreateIfNotExistsAsync(request));
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_OtherError_ThrowsAwsServiceException()
    {
        var request = NewTable();
        _sdk.Setup(s => s.CreateTableAsync(request, CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("LimitExceededException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.CreateIfNotExistsAsync(request));

        Assert.Equal("LimitExceededException", error.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_Table_ReturnsItsDescription()
    {
        var table = _faker.TableName();
        var description = new TableDescription { TableName = table, TableStatus = TableStatus.ACTIVE };
        _sdk.Setup(s => s.DescribeTableAsync(It.Is<DescribeTableRequest>(r => r.TableName == table),
                CancellationToken.None))
            .ReturnsAsync(new DescribeTableResponse { Table = description });

        Assert.Same(description, await _client.GetAsync(table));
    }

    [Fact]
    public async Task GetAsync_Missing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DescribeTableAsync(It.IsAny<DescribeTableRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ResourceNotFoundException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetAsync(_faker.TableName()));

        Assert.Equal("ResourceNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_Blank_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetAsync(" "));

    [Fact]
    public async Task ExistsAsync_Table_ReturnsTrue()
    {
        _sdk.Setup(s => s.DescribeTableAsync(It.IsAny<DescribeTableRequest>(), CancellationToken.None))
            .ReturnsAsync(new DescribeTableResponse { Table = new TableDescription() });

        Assert.True(await _client.ExistsAsync(_faker.TableName()));
    }

    [Fact]
    public async Task ExistsAsync_Missing_ReturnsFalse()
    {
        _sdk.Setup(s => s.DescribeTableAsync(It.IsAny<DescribeTableRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ResourceNotFoundException"));

        Assert.False(await _client.ExistsAsync(_faker.TableName()));
    }

    [Fact]
    public async Task ExistsAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DescribeTableAsync(It.IsAny<DescribeTableRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("AccessDeniedException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.ExistsAsync(_faker.TableName()));

        Assert.Equal("AccessDeniedException", error.ErrorCode);
    }

    [Fact]
    public async Task UpdateAsync_Request_SendsItAndReturnsTheDescription()
    {
        var request = new UpdateTableRequest { TableName = _faker.TableName(), DeletionProtectionEnabled = true };
        var description = new TableDescription { TableStatus = TableStatus.UPDATING };
        _sdk.Setup(s => s.UpdateTableAsync(request, CancellationToken.None))
            .ReturnsAsync(new UpdateTableResponse { TableDescription = description });

        Assert.Same(description, await _client.UpdateAsync(request));
    }

    [Fact]
    public async Task UpdateAsync_NoTable_ThrowsArgumentException() =>
        await Assert.ThrowsAsync<ArgumentException>(() => _client.UpdateAsync(new UpdateTableRequest()));

    [Fact]
    public async Task UpdateAsync_Null_ThrowsArgumentNullException() =>
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.UpdateAsync(null!));

    [Fact]
    public async Task DeleteAsync_Table_SendsTheDelete()
    {
        var table = _faker.TableName();
        _sdk.Setup(s => s.DeleteTableAsync(It.Is<DeleteTableRequest>(r => r.TableName == table),
                CancellationToken.None))
            .ReturnsAsync(new DeleteTableResponse());

        await _client.DeleteAsync(table);

        _sdk.VerifyAll();
    }

    [Fact]
    public async Task DeleteAsync_Missing_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteTableAsync(It.IsAny<DeleteTableRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ResourceNotFoundException"));

        await _client.DeleteAsync(_faker.TableName());
    }

    [Fact]
    public async Task DeleteAsync_ServiceRefuses_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteTableAsync(It.IsAny<DeleteTableRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("ValidationException"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.DeleteAsync(_faker.TableName()));

        Assert.Equal("ValidationException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DeleteAsync(_faker.TableName(), cancellation.Token));
    }

    [Fact]
    public async Task GetTableNamesAsync_TwoPages_StreamsEveryNameAndContinuesFromTheLastOne()
    {
        var starts = new List<string?>();
        _sdk.Setup(s => s.ListTablesAsync(It.IsAny<ListTablesRequest>(), CancellationToken.None))
            .ReturnsAsync((ListTablesRequest request, CancellationToken _) =>
            {
                starts.Add(request.ExclusiveStartTableName);
                return starts.Count == 1
                    ? new ListTablesResponse { TableNames = ["customers", "orders"], LastEvaluatedTableName = "orders" }
                    : new ListTablesResponse { TableNames = ["products"] };
            });

        var names = await _client.GetTableNamesAsync().ToListAsync();

        Assert.Equal(["customers", "orders", "products"], names);
        Assert.Equal([null, "orders"], starts);
    }

    [Fact]
    public async Task GetTableNamesAsync_ServiceFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ListTablesAsync(It.IsAny<ListTablesRequest>(), CancellationToken.None))
            .ThrowsAsync(AwsErrors.Of("AccessDeniedException"));

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetTableNamesAsync().ToListAsync().AsTask());
    }

    [Fact]
    public async Task GetTableNamesAsync_Cancelled_SendsNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetTableNamesAsync(cancellation.Token).ToListAsync().AsTask());
    }
}
