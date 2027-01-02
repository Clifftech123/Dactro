using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests.Infrastructure;

/// <summary>
/// Gives each test class a table of its own on the shared emulator, with the partition key <c>pk</c> and the sort key
/// <c>sk</c>, and deletes it afterwards.
/// </summary>
[Collection(AwsEmulatorCollection.Name)]
public abstract class DynamoDBTableTestBase(AwsEmulator emulator) : IAsyncLifetime
{
    protected IAmazonDynamoDB Sdk { get; } =
        new AmazonDynamoDBClient(emulator.Credentials, emulator.Configure(new AmazonDynamoDBConfig()));

    protected DynamoDBItemClient Client { get; private set; } = null!;

    protected string TableName { get; } = $"dactro-it-{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        await Sdk.CreateTableAsync(new CreateTableRequest
        {
            TableName = TableName,
            BillingMode = BillingMode.PAY_PER_REQUEST,
            AttributeDefinitions =
            [
                new AttributeDefinition("pk", ScalarAttributeType.S),
                new AttributeDefinition("sk", ScalarAttributeType.S),
            ],
            KeySchema = [new KeySchemaElement("pk", KeyType.HASH), new KeySchemaElement("sk", KeyType.RANGE)],
        });
        await WaitUntilActiveAsync();
        Client = new DynamoDBItemClient(Sdk);
    }

    public async Task DisposeAsync()
    {
        await Sdk.DeleteTableAsync(TableName);
        Sdk.Dispose();
    }

    // A new table takes items only once it is ACTIVE (Amazon DynamoDB API Reference, "CreateTable").
    private async Task WaitUntilActiveAsync()
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var table = await Sdk.DescribeTableAsync(TableName);
            if (table.Table.TableStatus == TableStatus.ACTIVE)
                return;
            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        throw new TimeoutException($"The table {TableName} did not become active within 10 seconds.");
    }

    protected static Dictionary<string, AttributeValue> Key(string pk, string sk) =>
        new() { ["pk"] = new AttributeValue { S = pk }, ["sk"] = new AttributeValue { S = sk } };

    protected static Dictionary<string, AttributeValue> Item(string pk, string sk, string status) =>
        new(Key(pk, sk)) { ["status"] = new AttributeValue { S = status } };
}
