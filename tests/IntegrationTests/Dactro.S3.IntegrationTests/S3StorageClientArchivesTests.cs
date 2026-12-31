using Amazon.S3;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientArchivesTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task RestoreAsync_ArchivedObject_StartsRestore()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("archived"),
            new S3UploadOptions { StorageClass = S3StorageClass.Glacier });

        await Client.RestoreAsync(BucketName, key, 1, new S3RestoreOptions { Tier = GlacierJobTier.Bulk });

        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.True(properties.RestoreInProgress is not null || properties.RestoreExpiration is not null);
    }

    [Fact]
    public async Task DownloadAsync_ArchivedObjectNotRestored_ThrowsInvalidObjectState()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("archived"),
            new S3UploadOptions { StorageClass = S3StorageClass.Glacier });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadAsync(BucketName, key));

        Assert.Equal("InvalidObjectState", error.ErrorCode);
    }

    [Theory]
    [InlineData("Expedited")]
    [InlineData("Standard")]
    [InlineData("Bulk")]
    public async Task RestoreAsync_EachTier_IsAccepted(string tier)
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("archived"),
            new S3UploadOptions { StorageClass = S3StorageClass.Glacier });

        await Client.RestoreAsync(BucketName, key, 2, new S3RestoreOptions { Tier = GlacierJobTier.FindValue(tier) });
    }

    [Fact]
    public async Task RestoreAsync_DeepArchive_StartsRestore()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("deep"),
            new S3UploadOptions { StorageClass = S3StorageClass.DeepArchive });

        await Client.RestoreAsync(BucketName, key, 1, new S3RestoreOptions { Tier = GlacierJobTier.Standard });
    }

    [Fact]
    public async Task RestoreAsync_VersionId_RestoresThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var archived = await Client.UploadAsync(BucketName, key, Content("archived"),
            new S3UploadOptions { StorageClass = S3StorageClass.Glacier });
        await Client.UploadAsync(BucketName, key, Content("current"));

        await Client.RestoreAsync(BucketName, key, 1, new S3RestoreOptions { VersionId = archived.VersionId });
    }

    [Fact]
    public async Task RestoreAsync_ObjectNotArchived_ThrowsAwsServiceException()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("standard"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.RestoreAsync(BucketName, key, 1));

        Assert.Equal("InvalidObjectState", error.ErrorCode);
    }

    [Fact]
    public async Task RestoreAsync_ObjectMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.RestoreAsync(BucketName, NewKey(), 1));

        Assert.Equal(System.Net.HttpStatusCode.NotFound, error.StatusCode);
    }
}
