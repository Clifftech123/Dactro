using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Dactro.DynamoDB.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.DynamoDB.IntegrationTests;

public sealed class DynamoDBTableClientTests(AwsEmulator emulator) : DynamoDBTableTestBase(emulator)
{
    private DynamoDBTableClient Tables => new(Sdk);

    private static CreateTableRequest NewTable(string name) => new()
    {
        TableName = name,
        BillingMode = BillingMode.PAY_PER_REQUEST,
        AttributeDefinitions = [new AttributeDefinition("pk", ScalarAttributeType.S)],
        KeySchema = [new KeySchemaElement("pk", KeyType.HASH)],
    };

    [Fact]
    public async Task CreateIfNotExistsAsync_ThenDelete_CreatesOnceAndDeletes()
    {
        var name = $"dactro-it-{Guid.NewGuid():N}";

        Assert.True(await Tables.CreateIfNotExistsAsync(NewTable(name)));
        Assert.False(await Tables.CreateIfNotExistsAsync(NewTable(name)));
        Assert.True(await Tables.ExistsAsync(name));
        Assert.Contains(name, await Tables.GetTableNamesAsync().ToListAsync());

        await Tables.DeleteAsync(name);
    }

    [Fact]
    public async Task DeleteAsync_Missing_DoesNothing() =>
        await Tables.DeleteAsync($"dactro-it-{Guid.NewGuid():N}");

    [Fact]
    public async Task ExistsAsync_Missing_ReturnsFalse() =>
        Assert.False(await Tables.ExistsAsync($"dactro-it-{Guid.NewGuid():N}"));

    [Fact]
    public async Task GetAsync_Table_ReturnsItsKeySchema()
    {
        var table = await Tables.GetAsync(TableName);

        Assert.Equal(TableStatus.ACTIVE, table.TableStatus);
        Assert.Equal(["pk", "sk"], table.KeySchema.Select(key => key.AttributeName));
    }

    [Fact]
    public async Task UpdateAsync_DeletionProtection_IsSetAndCleared()
    {
        var on = await Tables.UpdateAsync(new UpdateTableRequest
        {
            TableName = TableName,
            DeletionProtectionEnabled = true,
        });
        var off = await Tables.UpdateAsync(new UpdateTableRequest
        {
            TableName = TableName,
            DeletionProtectionEnabled = false,
        });

        Assert.True(on.DeletionProtectionEnabled);
        Assert.False(off.DeletionProtectionEnabled);
    }

    [Fact]
    public async Task SetTimeToLiveAsync_Enable_IsReadBack()
    {
        await Tables.SetTimeToLiveAsync(TableName, "expiresAt", true);

        var ttl = await Tables.GetTimeToLiveAsync(TableName);

        Assert.Equal("expiresAt", ttl.AttributeName);
        Assert.Contains(ttl.TimeToLiveStatus.Value, new[] { "ENABLED", "ENABLING" });
    }

    [Fact]
    public async Task CreateBackupAsync_ThenDelete_IsListedAndDeleted()
    {
        var backup = await Tables.CreateBackupAsync(TableName, "before-migration");

        Assert.Contains(backup.BackupArn,
            await Tables.GetBackupsAsync(new DynamoDBGetBackupsOptions { TableName = TableName })
                .Select(summary => summary.BackupArn).ToListAsync());
        Assert.Equal(TableName, (await Tables.GetBackupAsync(backup.BackupArn)).SourceTableDetails.TableName);

        await Tables.DeleteBackupAsync(backup.BackupArn);
        await Tables.DeleteBackupAsync(backup.BackupArn);
    }

    [Fact]
    public async Task SetPointInTimeRecoveryAsync_Enable_IsReadBack()
    {
        await Tables.SetPointInTimeRecoveryAsync(TableName, true);

        var backups = await Tables.GetContinuousBackupsAsync(TableName);

        Assert.Equal(PointInTimeRecoveryStatus.ENABLED,
            backups.PointInTimeRecoveryDescription.PointInTimeRecoveryStatus);
    }

    [Fact]
    public async Task SetContributorInsightsAsync_Enable_IsReadBack()
    {
        await Tables.SetContributorInsightsAsync(TableName, true);

        var insights = await Tables.GetContributorInsightsAsync(TableName);

        Assert.Contains(insights.Status!.Value, new[] { "ENABLED", "ENABLING" });
    }

    [Fact]
    public async Task GetLimitsAsync_Account_ReturnsLimits()
    {
        var limits = await Tables.GetLimitsAsync();

        Assert.True(limits.TableMaxReadCapacityUnits > 0);
    }
}
