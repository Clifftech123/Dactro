using System.Net;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.DynamoDB.UnitTests;

public sealed class DynamoDBItemClientItemsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4001);
    private readonly Mock<IAmazonDynamoDB> _sdk = new(MockBehavior.Strict);
    private readonly DynamoDBItemClient _client;

    public DynamoDBItemClientItemsTests() => _client = new DynamoDBItemClient(_sdk.Object);

    [Fact]
    public async Task PutAsync_Item_SendsItemToTheTable()
    {
        var table = _faker.TableName();
        var item = _faker.Item();
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback<PutItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutItemResponse());

        await _client.PutAsync(table, item);

        Assert.Equal(table, sent!.TableName);
        Assert.Equal(item, sent.Item);
        Assert.Null(sent.ConditionExpression);
        Assert.Null(sent.ExpressionAttributeNames);
        Assert.Null(sent.ExpressionAttributeValues);
    }

    [Fact]
    public async Task PutAsync_Condition_SendsConditionNamesAndValues()
    {
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback<PutItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutItemResponse());

        await _client.PutAsync(_faker.TableName(), _faker.Item(), new DynamoDBWriteOptions
        {
            ConditionExpression = "#v = :expected",
            ExpressionAttributeNames = new() { ["#v"] = "version" },
            ExpressionAttributeValues = new() { [":expected"] = new AttributeValue { N = "3" } },
        });

        Assert.Equal("#v = :expected", sent!.ConditionExpression);
        Assert.Equal("version", sent.ExpressionAttributeNames["#v"]);
        Assert.Equal("3", sent.ExpressionAttributeValues[":expected"].N);
    }

    [Fact]
    public async Task PutAsync_EmptyNamesAndValues_SendsNeither()
    {
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback<PutItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutItemResponse());

        await _client.PutAsync(_faker.TableName(), _faker.Item(), new DynamoDBWriteOptions
        {
            ConditionExpression = "attribute_not_exists(pk)",
            ExpressionAttributeNames = [],
            ExpressionAttributeValues = [],
        });

        Assert.Null(sent!.ExpressionAttributeNames);
        Assert.Null(sent.ExpressionAttributeValues);
    }

    [Fact]
    public async Task PutAsync_ItemChangedAfterTheCall_SendsTheItemAsItWas()
    {
        var item = new Dictionary<string, AttributeValue> { ["pk"] = new AttributeValue { S = "A" } };
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback<PutItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutItemResponse());

        await _client.PutAsync(_faker.TableName(), item);
        item["extra"] = new AttributeValue { S = "B" };

        Assert.Equal(["pk"], sent!.Item.Keys);
    }

    [Fact]
    public async Task PutAsync_ConditionDoesNotHold_ThrowsAwsServiceExceptionWithTheErrorCode()
    {
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new ConditionalCheckFailedException("The conditional request failed")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ConditionalCheckFailedException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.PutAsync(_faker.TableName(), _faker.Item(),
                new DynamoDBWriteOptions { ConditionExpression = "attribute_not_exists(pk)" }));

        Assert.Equal("ConditionalCheckFailedException", error.ErrorCode);
        Assert.Equal(HttpStatusCode.BadRequest, error.StatusCode);
    }

    [Fact]
    public async Task PutAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.PutAsync(_faker.TableName(), _faker.Item(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_BlankTable_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.PutAsync(" ", _faker.Item()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_EmptyItem_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.PutAsync(_faker.TableName(), new Dictionary<string, AttributeValue>()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_AttributeWithoutValue_ThrowsArgumentException()
    {
        var item = new Dictionary<string, AttributeValue> { ["pk"] = null! };

        await Assert.ThrowsAsync<ArgumentException>(() => _client.PutAsync(_faker.TableName(), item));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_NullItem_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.PutAsync(_faker.TableName(), null!));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAsync_ItemExists_ReturnsIt()
    {
        var table = _faker.TableName();
        var key = _faker.ItemKey();
        var stored = new Dictionary<string, AttributeValue>(key) { ["status"] = new AttributeValue { S = "SHIPPED" } };
        GetItemRequest? sent = null;
        _sdk.Setup(s => s.GetItemAsync(It.IsAny<GetItemRequest>(), CancellationToken.None))
            .Callback<GetItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetItemResponse { Item = stored });

        var item = await _client.GetAsync(table, key);

        Assert.Equal("SHIPPED", item!["status"].S);
        Assert.Equal(table, sent!.TableName);
        Assert.Equal(key, sent.Key);
        Assert.Null(sent.ConsistentRead);
    }

    [Fact]
    public async Task GetAsync_NoItem_ReturnsNull()
    {
        _sdk.Setup(s => s.GetItemAsync(It.IsAny<GetItemRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetItemResponse());

        var item = await _client.GetAsync(_faker.TableName(), _faker.ItemKey());

        Assert.Null(item);
    }

    [Fact]
    public async Task GetAsync_Options_SendsConsistentReadAndProjection()
    {
        GetItemRequest? sent = null;
        _sdk.Setup(s => s.GetItemAsync(It.IsAny<GetItemRequest>(), CancellationToken.None))
            .Callback<GetItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetItemResponse());

        await _client.GetAsync(_faker.TableName(), _faker.ItemKey(), new DynamoDBGetOptions
        {
            ConsistentRead = true,
            ProjectionExpression = "#s, total",
            ExpressionAttributeNames = new() { ["#s"] = "status" },
        });

        Assert.True(sent!.ConsistentRead);
        Assert.Equal("#s, total", sent.ProjectionExpression);
        Assert.Equal("status", sent.ExpressionAttributeNames["#s"]);
    }

    [Fact]
    public async Task GetAsync_KeyWithThreeAttributes_ThrowsArgumentException()
    {
        var key = _faker.ItemKey();
        key["status"] = new AttributeValue { S = "PLACED" };

        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetAsync(_faker.TableName(), key));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetAsync_TableMissing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetItemAsync(It.IsAny<GetItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new ResourceNotFoundException("Requested resource not found")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ResourceNotFoundException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.GetAsync(_faker.TableName(), _faker.ItemKey()));

        Assert.Equal("ResourceNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task GetAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetAsync(_faker.TableName(), _faker.ItemKey(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_Expression_SendsItAndReturnsTheItemAfterTheUpdate()
    {
        var key = _faker.ItemKey();
        UpdateItemRequest? sent = null;
        _sdk.Setup(s => s.UpdateItemAsync(It.IsAny<UpdateItemRequest>(), CancellationToken.None))
            .Callback<UpdateItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new UpdateItemResponse
            {
                Attributes = new(key) { ["views"] = new AttributeValue { N = "8" } },
            });

        var item = await _client.UpdateAsync(_faker.TableName(), key, "ADD #views :one", new DynamoDBWriteOptions
        {
            ExpressionAttributeNames = new() { ["#views"] = "views" },
            ExpressionAttributeValues = new() { [":one"] = new AttributeValue { N = "1" } },
        });

        Assert.Equal("8", item["views"].N);
        Assert.Equal("ADD #views :one", sent!.UpdateExpression);
        Assert.Equal(ReturnValue.ALL_NEW, sent.ReturnValues);
        Assert.Equal(key, sent.Key);
        Assert.Equal("1", sent.ExpressionAttributeValues[":one"].N);
    }

    [Fact]
    public async Task UpdateAsync_ConditionDoesNotHold_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.UpdateItemAsync(It.IsAny<UpdateItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new ConditionalCheckFailedException("The conditional request failed")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "ConditionalCheckFailedException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.UpdateAsync(_faker.TableName(), _faker.ItemKey(), "SET #s = :s", new DynamoDBWriteOptions
            {
                ConditionExpression = "attribute_exists(pk)",
            }));

        Assert.Equal("ConditionalCheckFailedException", error.ErrorCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task UpdateAsync_BlankExpression_ThrowsArgumentException(string updateExpression)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UpdateAsync(_faker.TableName(), _faker.ItemKey(), updateExpression));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.UpdateAsync(_faker.TableName(), _faker.ItemKey(), "SET a = :a", null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteAsync_Condition_SendsKeyAndCondition()
    {
        var table = _faker.TableName();
        var key = _faker.ItemKey();
        DeleteItemRequest? sent = null;
        _sdk.Setup(s => s.DeleteItemAsync(It.IsAny<DeleteItemRequest>(), CancellationToken.None))
            .Callback<DeleteItemRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new DeleteItemResponse());

        await _client.DeleteAsync(table, key, new DynamoDBWriteOptions
        {
            ConditionExpression = "#s = :placed",
            ExpressionAttributeNames = new() { ["#s"] = "status" },
            ExpressionAttributeValues = new() { [":placed"] = new AttributeValue { S = "PLACED" } },
        });

        Assert.Equal(table, sent!.TableName);
        Assert.Equal(key, sent.Key);
        Assert.Equal("#s = :placed", sent.ConditionExpression);
    }

    [Fact]
    public async Task DeleteAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteItemAsync(It.IsAny<DeleteItemRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonDynamoDBException("not authorized to perform: dynamodb:DeleteItem")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "AccessDeniedException",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteAsync(_faker.TableName(), _faker.ItemKey()));

        Assert.Equal("AccessDeniedException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteAsync_EmptyKey_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.DeleteAsync(_faker.TableName(), new Dictionary<string, AttributeValue>()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DeleteAsync(_faker.TableName(), _faker.ItemKey(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PutAsync_ReturnAllOld_ReturnsTheReplacedItem()
    {
        var old = _faker.Item();
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback((PutItemRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new PutItemResponse { Attributes = old });

        var replaced = await _client.PutAsync(_faker.TableName(), _faker.Item(),
            new DynamoDBWriteOptions { ReturnValues = ReturnValue.ALL_OLD });

        Assert.Equal(ReturnValue.ALL_OLD, sent!.ReturnValues);
        Assert.Equal(old, replaced);
    }

    [Fact]
    public async Task PutAsync_NoReturnValues_ReturnsNull()
    {
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .ReturnsAsync(new PutItemResponse());

        Assert.Null(await _client.PutAsync(_faker.TableName(), _faker.Item()));
    }

    [Fact]
    public async Task PutAsync_ReturnValuesOnConditionCheckFailure_SendsIt()
    {
        PutItemRequest? sent = null;
        _sdk.Setup(s => s.PutItemAsync(It.IsAny<PutItemRequest>(), CancellationToken.None))
            .Callback((PutItemRequest request, CancellationToken _) => sent = request)
            .ReturnsAsync(new PutItemResponse());

        await _client.PutAsync(_faker.TableName(), _faker.Item(), new DynamoDBWriteOptions
        {
            ConditionExpression = "attribute_not_exists(pk)",
            ReturnValuesOnConditionCheckFailure = ReturnValuesOnConditionCheckFailure.ALL_OLD,
        });

        Assert.Equal(ReturnValuesOnConditionCheckFailure.ALL_OLD, sent!.ReturnValuesOnConditionCheckFailure);
    }

    [Fact]
    public async Task DeleteAsync_ReturnAllOld_ReturnsTheDeletedItem()
    {
        var old = _faker.Item();
        _sdk.Setup(s => s.DeleteItemAsync(It.Is<DeleteItemRequest>(r => r.ReturnValues == ReturnValue.ALL_OLD),
                CancellationToken.None))
            .ReturnsAsync(new DeleteItemResponse { Attributes = old });

        var deleted = await _client.DeleteAsync(_faker.TableName(), _faker.ItemKey(),
            new DynamoDBWriteOptions { ReturnValues = ReturnValue.ALL_OLD });

        Assert.Equal(old, deleted);
    }

    [Fact]
    public async Task UpdateAsync_ReturnUpdatedOld_SendsItInsteadOfAllNew()
    {
        var before = new Dictionary<string, AttributeValue> { ["status"] = new() { S = "PLACED" } };
        _sdk.Setup(s => s.UpdateItemAsync(It.Is<UpdateItemRequest>(r => r.ReturnValues == ReturnValue.UPDATED_OLD),
                CancellationToken.None))
            .ReturnsAsync(new UpdateItemResponse { Attributes = before });

        var result = await _client.UpdateAsync(_faker.TableName(), _faker.ItemKey(), "SET #s = :s",
            new DynamoDBWriteOptions { ReturnValues = ReturnValue.UPDATED_OLD });

        Assert.Equal(before, result);
    }
}
