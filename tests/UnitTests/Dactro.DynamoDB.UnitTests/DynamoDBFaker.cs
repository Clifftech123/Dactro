using System.Globalization;
using Amazon.DynamoDBv2.Model;
using Bogus;

namespace Dactro.DynamoDB.UnitTests;

/// <summary>
/// Synthetic DynamoDB tables, keys and items for tests. Nothing here is a real AWS resource.
/// </summary>
internal static class DynamoDBFaker
{
    /// <summary>Gets a table name such as <c>dactro-test-a1b2c3</c>.</summary>
    internal static string TableName(this Faker faker) =>
        $"dactro-test-{faker.Random.AlphaNumeric(8).ToLowerInvariant()}";

    /// <summary>Gets a key of a table with a partition key <c>pk</c> and a sort key <c>sk</c>.</summary>
    internal static Dictionary<string, AttributeValue> ItemKey(this Faker faker) =>
        new()
        {
            ["pk"] = new AttributeValue { S = $"CUSTOMER#{faker.Random.AlphaNumeric(8)}" },
            ["sk"] = new AttributeValue { S = $"ORDER#{faker.Random.Number(1, 99_999):D5}" },
        };

    /// <summary>Gets an order item with its key, a total and a status.</summary>
    internal static Dictionary<string, AttributeValue> Item(this Faker faker)
    {
        var item = faker.ItemKey();
        var total = faker.Finance.Amount(1, 500).ToString("F2", CultureInfo.InvariantCulture);
        item["total"] = new AttributeValue { N = total };
        item["status"] = new AttributeValue { S = faker.PickRandom("PLACED", "SHIPPED", "DELIVERED") };
        return item;
    }
}
