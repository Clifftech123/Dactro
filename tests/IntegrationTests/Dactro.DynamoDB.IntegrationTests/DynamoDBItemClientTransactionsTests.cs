using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientTransactionsTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    private static Dictionary<string, AttributeValue> Placed => Item("CUSTOMER#1", "ORDER#1", "PLACED");

    [Fact]
    public async Task TransactWriteAsync_PutAndDelete_WritesBoth()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "CART#1", "OPEN"));

        await Client.TransactWriteAsync([
            new TransactWriteItem { Put = new Put { TableName = TableName, Item = Placed } },
            new TransactWriteItem { Delete = new Delete { TableName = TableName, Key = Key("CUSTOMER#1", "CART#1") } },
        ], Guid.NewGuid().ToString());

        Assert.NotNull(await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#1")));
        Assert.Null(await Client.GetAsync(TableName, Key("CUSTOMER#1", "CART#1")));
    }

    [Fact]
    public async Task TransactWriteAsync_ConditionFails_WritesNothing()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.TransactWriteAsync([
            new TransactWriteItem { Put = new Put { TableName = TableName, Item = Placed } },
            new TransactWriteItem
            {
                ConditionCheck = new ConditionCheck
                {
                    TableName = TableName,
                    Key = Key("CUSTOMER#1", "CART#1"),
                    ConditionExpression = "attribute_exists(pk)",
                },
            },
        ]));

        Assert.Equal("TransactionCanceledException", error.ErrorCode);
        Assert.Null(await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#1")));
    }

    [Fact]
    public async Task TransactGetAsync_FoundAndMissing_ReturnsItemsInOrder()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#1", "PLACED"));

        var items = await Client.TransactGetAsync([
            new TransactGetItem { Get = new Get { TableName = TableName, Key = Key("CUSTOMER#1", "ORDER#9") } },
            new TransactGetItem { Get = new Get { TableName = TableName, Key = Key("CUSTOMER#1", "ORDER#1") } },
        ]);

        Assert.Null(items[0]);
        Assert.Equal("PLACED", items[1]!["status"].S);
    }

    [Fact]
    public async Task GetManyAsync_FoundAndMissingKeys_ReturnsTheFoundItems()
    {
        await Client.PutManyAsync(TableName,
            Enumerable.Range(1, 120).Select(order => Item("CUSTOMER#1", $"ORDER#{order:D3}", "PLACED")));

        var result = await Client.GetManyAsync(TableName,
            Enumerable.Range(1, 130).Select(order => Key("CUSTOMER#1", $"ORDER#{order:D3}")));

        Assert.Equal(120, result.Items.Count);
        Assert.Empty(result.UnprocessedKeys);
    }
}
