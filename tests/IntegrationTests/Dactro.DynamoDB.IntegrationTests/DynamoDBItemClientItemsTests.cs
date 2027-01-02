using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientItemsTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    [Fact]
    public async Task PutAsync_ThenGetAsync_ReturnsTheItem()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#1", "PLACED"));

        var item = await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#1"), new DynamoDBGetOptions
        {
            ConsistentRead = true,
        });

        Assert.Equal("PLACED", item!["status"].S);
    }

    [Fact]
    public async Task GetAsync_NoItem_ReturnsNull() =>
        Assert.Null(await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#404")));

    [Fact]
    public async Task PutAsync_OnlyIfNewAndItemExists_KeepsTheItemAndThrowsConditionalCheckFailed()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#2", "PLACED"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#2", "SHIPPED"),
                new DynamoDBWriteOptions { ConditionExpression = "attribute_not_exists(pk)" }));

        Assert.Equal("ConditionalCheckFailedException", error.ErrorCode);
        var item = await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#2"),
            new DynamoDBGetOptions { ConsistentRead = true });
        Assert.Equal("PLACED", item!["status"].S);
    }

    [Fact]
    public async Task UpdateAsync_Counter_ReturnsTheItemAfterEachUpdate()
    {
        var key = Key("CUSTOMER#1", "ORDER#3");
        var options = new DynamoDBWriteOptions
        {
            // "views" is a DynamoDB reserved word, so the expression names it through a placeholder.
            ExpressionAttributeNames = new() { ["#views"] = "views" },
            ExpressionAttributeValues = new() { [":one"] = new AttributeValue { N = "1" } },
        };

        await Client.UpdateAsync(TableName, key, "ADD #views :one", options);
        var item = await Client.UpdateAsync(TableName, key, "ADD #views :one", options);

        Assert.Equal("2", item["views"].N);
    }

    [Fact]
    public async Task UpdateAsync_OnlyIfExistsAndNoItem_ThrowsConditionalCheckFailed()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UpdateAsync(TableName, Key("CUSTOMER#1", "ORDER#404"), "SET #s = :s", new DynamoDBWriteOptions
            {
                ConditionExpression = "attribute_exists(pk)",
                ExpressionAttributeNames = new() { ["#s"] = "status" },
                ExpressionAttributeValues = new() { [":s"] = new AttributeValue { S = "SHIPPED" } },
            }));

        Assert.Equal("ConditionalCheckFailedException", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteAsync_ItemExists_DeletesIt()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#4", "PLACED"));

        await Client.DeleteAsync(TableName, Key("CUSTOMER#1", "ORDER#4"));

        Assert.Null(await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#4"),
            new DynamoDBGetOptions { ConsistentRead = true }));
    }

    [Fact]
    public async Task DeleteAsync_NoItem_DoesNothing() =>
        await Client.DeleteAsync(TableName, Key("CUSTOMER#1", "ORDER#404"));

    [Fact]
    public async Task GetAsync_TableMissing_ThrowsResourceNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.GetAsync($"dactro-missing-{Guid.NewGuid():N}", Key("CUSTOMER#1", "ORDER#1")));

        Assert.Equal("ResourceNotFoundException", error.ErrorCode);
    }

    [Fact]
    public async Task PutAsync_ReturnAllOld_ReturnsTheReplacedItem()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#1", "PLACED"));

        var replaced = await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#1", "SHIPPED"),
            new DynamoDBWriteOptions { ReturnValues = ReturnValue.ALL_OLD });

        Assert.Equal("PLACED", replaced!["status"].S);
    }
}
