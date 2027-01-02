using Amazon.DynamoDBv2;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientScansTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    [Fact]
    public async Task ScanAsync_SmallPages_ReadsEveryItem()
    {
        await Client.PutManyAsync(TableName,
            Enumerable.Range(1, 12).Select(order => Item($"CUSTOMER#{order % 3}", $"ORDER#{order:D2}", "PLACED")));

        var items = await Client.ScanAsync(TableName, new DynamoDBScanOptions { Limit = 5 }).ToListAsync();

        Assert.Equal(12, items.Count);
    }

    [Fact]
    public async Task ScanAsync_Filter_ReturnsOnlyMatchingItems()
    {
        await Client.PutManyAsync(TableName, [
            Item("CUSTOMER#1", "ORDER#1", "PLACED"),
            Item("CUSTOMER#2", "ORDER#1", "SHIPPED"),
            Item("CUSTOMER#3", "ORDER#1", "SHIPPED"),
        ]);

        var shipped = await Client.ScanAsync(TableName, new DynamoDBScanOptions
        {
            FilterExpression = "#status = :status",
            ExpressionAttributeNames = new() { ["#status"] = "status" },
            ExpressionAttributeValues = new() { [":status"] = new() { S = "SHIPPED" } },
        }).ToListAsync();

        Assert.Equal(2, shipped.Count);
    }

    [Fact]
    public async Task ScanPageAsync_LastEvaluatedKey_ContinuesWhereThePageStopped()
    {
        await Client.PutManyAsync(TableName,
            Enumerable.Range(1, 4).Select(order => Item("CUSTOMER#1", $"ORDER#{order}", "PLACED")));

        var first = await Client.ScanPageAsync(TableName, new DynamoDBScanOptions { Limit = 3 });
        var second = await Client.ScanPageAsync(TableName,
            new DynamoDBScanOptions { Limit = 3, ExclusiveStartKey = first.LastEvaluatedKey });

        Assert.Equal(3, first.Items.Count);
        Assert.NotNull(first.LastEvaluatedKey);
        Assert.Single(second.Items);
    }

    [Fact]
    public async Task ScanPageAsync_SelectCount_CountsWithoutItems()
    {
        await Client.PutManyAsync(TableName,
            Enumerable.Range(1, 5).Select(order => Item("CUSTOMER#1", $"ORDER#{order}", "PLACED")));

        var page = await Client.ScanPageAsync(TableName, new DynamoDBScanOptions { Select = Select.COUNT });

        Assert.Empty(page.Items);
        Assert.Equal(5, page.Count);
        Assert.Equal(5, page.ScannedCount);
    }
}
