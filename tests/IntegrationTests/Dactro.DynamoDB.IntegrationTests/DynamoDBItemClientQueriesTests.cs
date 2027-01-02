using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBItemClientQueriesTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    private static readonly DynamoDBQueryOptions s_customer1 = new()
    {
        ExpressionAttributeValues = new() { [":pk"] = new AttributeValue { S = "CUSTOMER#1" } },
        ConsistentRead = true,
    };

    [Fact]
    public async Task QueryAsync_SmallPages_StreamsEveryItemOfThePartitionInOrder()
    {
        await SeedAsync();

        var items = await Client.QueryAsync(TableName, "pk = :pk", new DynamoDBQueryOptions
        {
            ExpressionAttributeValues = s_customer1.ExpressionAttributeValues,
            ConsistentRead = true,
            Limit = 2,
        }).ToListAsync();

        Assert.Equal(["ORDER#1", "ORDER#2", "ORDER#3", "ORDER#4", "ORDER#5"], items.Select(item => item["sk"].S));
    }

    [Fact]
    public async Task QueryPageAsync_ContinuedFromEachLastKey_ReadsEveryItemOnce()
    {
        await SeedAsync();
        var seen = new List<string>();
        Dictionary<string, AttributeValue>? next = null;

        do
        {
            var page = await Client.QueryPageAsync(TableName, "pk = :pk", new DynamoDBQueryOptions
            {
                ExpressionAttributeValues = s_customer1.ExpressionAttributeValues,
                ConsistentRead = true,
                Limit = 2,
                ExclusiveStartKey = next,
            });
            seen.AddRange(page.Items.Select(item => item["sk"].S));
            next = page.LastEvaluatedKey;
        } while (next is not null);

        Assert.Equal(["ORDER#1", "ORDER#2", "ORDER#3", "ORDER#4", "ORDER#5"], seen);
    }

    [Fact]
    public async Task QueryAsync_DescendingWithFilter_ReturnsMatchingItemsNewestFirst()
    {
        await SeedAsync();

        var items = await Client.QueryAsync(TableName, "pk = :pk", new DynamoDBQueryOptions
        {
            FilterExpression = "#s = :shipped",
            ExpressionAttributeNames = new() { ["#s"] = "status" },
            ExpressionAttributeValues = new(s_customer1.ExpressionAttributeValues!)
            {
                [":shipped"] = new AttributeValue { S = "SHIPPED" },
            },
            ScanIndexForward = false,
            ConsistentRead = true,
        }).ToListAsync();

        Assert.Equal(["ORDER#4", "ORDER#2"], items.Select(item => item["sk"].S));
    }

    private async Task SeedAsync()
    {
        for (var order = 1; order <= 5; order++)
        {
            var status = order % 2 == 0 ? "SHIPPED" : "PLACED";
            await Client.PutAsync(TableName, Item("CUSTOMER#1", $"ORDER#{order}", status));
        }

        await Client.PutAsync(TableName, Item("CUSTOMER#2", "ORDER#1", "PLACED"));
    }
}
