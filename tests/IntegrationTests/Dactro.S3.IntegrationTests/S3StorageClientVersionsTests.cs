using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientVersionsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        await EnableVersioningAsync();
    }

    [Fact]
    public async Task GetObjectVersionsAsync_WritesAndDelete_ListsEveryVersionAndTheDeleteMarker()
    {
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("one"));
        var second = await Client.UploadAsync(BucketName, key, Content("two!"));
        await Client.DeleteAsync(BucketName, key);

        var versions = await Client.GetObjectVersionsAsync(BucketName, key).ToListAsync();

        Assert.Equal(3, versions.Count);
        var marker = Assert.Single(versions, version => version.IsDeleteMarker);
        Assert.True(marker.IsLatest);
        Assert.Null(marker.Size);
        var stored = versions.Where(version => !version.IsDeleteMarker).ToList();
        Assert.Equal(new[] { first.VersionId, second.VersionId }.Order(), stored.Select(v => v.VersionId).Order());
        Assert.Equal(4, stored.Single(version => version.VersionId == second.VersionId).Size);
        Assert.All(stored, version => Assert.False(version.IsLatest));
    }

    [Fact]
    public async Task GetObjectVersionsAsync_DeleteMarkerRemoved_BringsTheObjectBack()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("kept"));
        await Client.DeleteAsync(BucketName, key);
        var marker = await Client.GetObjectVersionsAsync(BucketName, key).SingleAsync(v => v.IsDeleteMarker);

        await Client.DeleteAsync(BucketName, key, new S3DeleteOptions { VersionId = marker.VersionId });

        Assert.Equal("kept", await ReadAsync(key));
    }

    [Fact]
    public async Task GetObjectVersionsAsync_Prefix_ListsOnlyKeysUnderIt()
    {
        await Client.UploadAsync(BucketName, "logs/a", Content("a"));
        await Client.UploadAsync(BucketName, "data/b", Content("b"));

        var versions = await Client.GetObjectVersionsAsync(BucketName, "logs/").ToListAsync();

        Assert.Equal("logs/a", Assert.Single(versions).Key);
    }
}
