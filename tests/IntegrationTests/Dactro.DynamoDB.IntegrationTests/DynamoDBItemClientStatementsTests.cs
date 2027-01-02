using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientStatementsTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    private static AttributeValue S(string value) => new() { S = value };

    [Fact]
    public async Task ExecuteStatementAsync_InsertThenSelect_ReadsTheItem()
    {
        await Client.ExecuteStatementAsync($"INSERT INTO \"{TableName}\" VALUE {{'pk': ?, 'sk': ?, 'status': ?}}",
            [new() { S = "CUSTOMER#1" }, new() { S = "ORDER#1" }, new() { S = "PLACED" }]);

        var page = await Client.ExecuteStatementAsync($"SELECT * FROM \"{TableName}\" WHERE pk = ?",
            [new() { S = "CUSTOMER#1" }], new DynamoDBStatementOptions { ConsistentRead = true });

        Assert.Equal("PLACED", Assert.Single(page.Items)["status"].S);
    }

    [Fact]
    public async Task ExecuteStatementsAsync_OneFails_ReturnsItsErrorAndRunsTheOthers()
    {
        await Client.PutAsync(TableName, Item("CUSTOMER#1", "ORDER#1", "PLACED"));
        var insert = $"INSERT INTO \"{TableName}\" VALUE {{'pk': ?, 'sk': ?}}";

        var responses = await Client.ExecuteStatementsAsync([
            new BatchStatementRequest { Statement = insert, Parameters = [S("CUSTOMER#1"), S("ORDER#1")] },
            new BatchStatementRequest { Statement = insert, Parameters = [S("CUSTOMER#1"), S("ORDER#2")] },
        ]);

        Assert.NotNull(responses[0].Error);
        Assert.Null(responses[1].Error);
        Assert.NotNull(await Client.GetAsync(TableName, Key("CUSTOMER#1", "ORDER#2")));
    }

    [Fact]
    public async Task ExecuteTransactionAsync_Updates_AppliesEvery()
    {
        await Client.PutManyAsync(TableName,
            [Item("CUSTOMER#1", "ORDER#1", "PLACED"), Item("CUSTOMER#1", "ORDER#2", "PLACED")]);
        var update = $"UPDATE \"{TableName}\" SET status = 'SHIPPED' WHERE pk = ? AND sk = ?";

        await Client.ExecuteTransactionAsync([
            new ParameterizedStatement { Statement = update, Parameters = [S("CUSTOMER#1"), S("ORDER#1")] },
            new ParameterizedStatement { Statement = update, Parameters = [S("CUSTOMER#1"), S("ORDER#2")] },
        ]);

        var shipped = await Client.QueryAsync(TableName, "pk = :pk", new DynamoDBQueryOptions
        {
            ExpressionAttributeValues = new() { [":pk"] = new() { S = "CUSTOMER#1" } },
            ConsistentRead = true,
        }).Select(item => item["status"].S).ToListAsync();
        Assert.Equal(["SHIPPED", "SHIPPED"], shipped);
    }
}
