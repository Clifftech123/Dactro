using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3BucketClientReportsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task SetAnalyticsConfigurationAsync_Configurations_CanBeReadListedAndDeleted()
    {
        Assert.Null(await Buckets.GetAnalyticsConfigurationAsync(BucketName, "missing"));

        foreach (var id in new[] { "a", "b" })
            await Buckets.SetAnalyticsConfigurationAsync(BucketName, new AnalyticsConfiguration
            {
                AnalyticsId = id,
                StorageClassAnalysis = new StorageClassAnalysis(),
            });

        Assert.Equal("a", (await Buckets.GetAnalyticsConfigurationAsync(BucketName, "a"))!.AnalyticsId);
        Assert.Equal(["a", "b"],
            (await Buckets.GetAnalyticsConfigurationsAsync(BucketName).ToListAsync()).Select(c => c.AnalyticsId).Order());
        await Buckets.DeleteAnalyticsConfigurationAsync(BucketName, "a");
        await Buckets.DeleteAnalyticsConfigurationAsync(BucketName, "a");
        Assert.Null(await Buckets.GetAnalyticsConfigurationAsync(BucketName, "a"));
    }

    [Fact]
    public async Task SetInventoryConfigurationAsync_DailyCsvReport_CanBeReadListedAndDeleted()
    {
        var destination = await CreateBucketAsync();
        Assert.Null(await Buckets.GetInventoryConfigurationAsync(BucketName, "daily"));

        await Buckets.SetInventoryConfigurationAsync(BucketName, new InventoryConfiguration
        {
            InventoryId = "daily",
            IsEnabled = true,
            IncludedObjectVersions = InventoryIncludedObjectVersions.Current,
            Schedule = new InventorySchedule { Frequency = InventoryFrequency.Daily },
            Destination = new InventoryDestination
            {
                S3BucketDestination = new InventoryS3BucketDestination
                {
                    BucketName = $"arn:aws:s3:::{destination}",
                    InventoryFormat = InventoryFormat.CSV,
                },
            },
        });

        Assert.Equal(InventoryFrequency.Daily,
            (await Buckets.GetInventoryConfigurationAsync(BucketName, "daily"))!.Schedule.Frequency);
        Assert.Equal("daily", Assert.Single(await Buckets.GetInventoryConfigurationsAsync(BucketName).ToListAsync())
            .InventoryId);
        await Buckets.DeleteInventoryConfigurationAsync(BucketName, "daily");
        Assert.Empty(await Buckets.GetInventoryConfigurationsAsync(BucketName).ToListAsync());
    }

    [Fact]
    public async Task SetMetricsConfigurationAsync_PrefixFilter_CanBeReadListedAndDeleted()
    {
        Assert.Null(await Buckets.GetMetricsConfigurationAsync(BucketName, "uploads"));

        await Buckets.SetMetricsConfigurationAsync(BucketName, new MetricsConfiguration
        {
            MetricsId = "uploads",
            MetricsFilter = new MetricsFilter { MetricsFilterPredicate = new MetricsPrefixPredicate("uploads/") },
        });

        Assert.Equal("uploads", (await Buckets.GetMetricsConfigurationAsync(BucketName, "uploads"))!.MetricsId);
        Assert.Single(await Buckets.GetMetricsConfigurationsAsync(BucketName).ToListAsync());
        await Buckets.DeleteMetricsConfigurationAsync(BucketName, "uploads");
        Assert.Null(await Buckets.GetMetricsConfigurationAsync(BucketName, "uploads"));
    }

    [Fact]
    public async Task SetIntelligentTieringConfigurationAsync_ArchiveTier_CanBeReadListedAndDeleted()
    {
        Assert.Null(await Buckets.GetIntelligentTieringConfigurationAsync(BucketName, "archive"));

        await Buckets.SetIntelligentTieringConfigurationAsync(BucketName, new IntelligentTieringConfiguration
        {
            IntelligentTieringId = "archive",
            Status = IntelligentTieringStatus.Enabled,
            Tierings = [new Tiering { AccessTier = IntelligentTieringAccessTier.ARCHIVE_ACCESS, Days = 90 }],
        });

        Assert.Equal(90, (await Buckets.GetIntelligentTieringConfigurationAsync(BucketName, "archive"))!
            .Tierings[0].Days);
        Assert.Single(await Buckets.GetIntelligentTieringConfigurationsAsync(BucketName).ToListAsync());
        await Buckets.DeleteIntelligentTieringConfigurationAsync(BucketName, "archive");
        Assert.Null(await Buckets.GetIntelligentTieringConfigurationAsync(BucketName, "archive"));
    }

    [Fact]
    public async Task GetMetadataConfigurationAsync_NeverTurnedOn_ReturnsNullAndDeleteDoesNothing()
    {
        Assert.Null(await Buckets.GetMetadataConfigurationAsync(BucketName));

        await Buckets.DeleteMetadataConfigurationAsync(BucketName);
    }

    [Fact]
    public async Task CreateMetadataConfigurationAsync_JournalTable_BecomesActiveAndCanBeUpdatedAndDeleted()
    {
        await Buckets.CreateMetadataConfigurationAsync(BucketName, new MetadataConfiguration
        {
            JournalTableConfiguration = new JournalTableConfiguration
            {
                RecordExpiration = new RecordExpiration { Expiration = ExpirationState.Disabled },
            },
        });

        // A new table starts as CREATING, and AWS changes only an ACTIVE one.
        var status = "";
        for (var attempt = 0; attempt < 60 && status != "ACTIVE"; attempt++)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500));
            status = (await Buckets.GetMetadataConfigurationAsync(BucketName))!.JournalTableConfigurationResult.TableStatus;
        }
        Assert.Equal("ACTIVE", status);
        await Buckets.UpdateMetadataJournalTableAsync(BucketName, new JournalTableConfigurationUpdates
        {
            RecordExpiration = new RecordExpiration { Expiration = ExpirationState.Enabled, Days = 30 },
        });
        await Buckets.DeleteMetadataConfigurationAsync(BucketName);
        Assert.Null(await Buckets.GetMetadataConfigurationAsync(BucketName));
    }
}
