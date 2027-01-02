using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientBatchesTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    private static readonly DynamoDBQueryOptions s_customer1 = new()
    {
        ExpressionAttributeValues = new() { [":pk"] = new AttributeValue { S = "CUSTOMER#1" } },
        ConsistentRead = true,
    };

    [Fact]
    public async Task PutManyAsync_60Items_WritesEveryItem()
    {
        var items = Enumerable.Range(1, 60).Select(order => Item("CUSTOMER#1", $"ORDER#{order:D2}", "PLACED"));

        var result = await Client.PutManyAsync(TableName, items);

        Assert.Empty(result.UnprocessedItems);
        Assert.Equal(60, await Client.QueryAsync(TableName, "pk = :pk", s_customer1).CountAsync());
    }

    [Fact]
    public async Task DeleteManyAsync_ExistingAndMissingKeys_DeletesTheExistingOnes()
    {
        await Client.PutManyAsync(TableName,
            Enumerable.Range(1, 30).Select(order => Item("CUSTOMER#1", $"ORDER#{order:D2}", "PLACED")));

        var result = await Client.DeleteManyAsync(TableName,
            Enumerable.Range(1, 35).Select(order => Key("CUSTOMER#1", $"ORDER#{order:D2}")));

        Assert.Empty(result.UnprocessedItems);
        Assert.Equal(0, await Client.QueryAsync(TableName, "pk = :pk", s_customer1).CountAsync());
    }

    [Fact]
    public async Task PutManyAsync_SameKeyTwiceInABatch_ThrowsValidationException()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.PutManyAsync(TableName,
                [Item("CUSTOMER#1", "ORDER#1", "PLACED"), Item("CUSTOMER#1", "ORDER#1", "SHIPPED")]));

        Assert.Equal("ValidationException", error.ErrorCode);
    }
}
