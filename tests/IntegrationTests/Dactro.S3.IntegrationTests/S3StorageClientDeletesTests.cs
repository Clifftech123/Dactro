using System.Net;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientDeletesTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task DeleteAsync_ObjectExists_DeletesIt()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        await Client.DeleteAsync(BucketName, key);

        Assert.False(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task DeleteAsync_ObjectMissing_DoesNothing() =>
        await Client.DeleteAsync(BucketName, NewKey());

    [Fact]
    public async Task DeleteAsync_BucketMissing_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DeleteAsync($"dactro-missing-{Guid.NewGuid():N}", NewKey()));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteAsync_IfMatchOtherETag_ThrowsPreconditionFailedAndKeepsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("keep"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DeleteAsync(BucketName, key, new S3DeleteOptions { IfMatch = "\"not-the-etag\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.True(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task DeleteAsync_VersionedBucket_AddsDeleteMarkerAndKeepsVersions()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));

        await Client.DeleteAsync(BucketName, key);

        Assert.False(await Client.ExistsAsync(BucketName, key));
        Assert.Equal("first", await ReadAsync(key, first.VersionId));
        var versions = await Sdk.ListVersionsAsync(new ListVersionsRequest { BucketName = BucketName, Prefix = key });
        Assert.Contains(versions.Versions, v => v.IsDeleteMarker == true);
    }

    [Fact]
    public async Task DeleteAsync_VersionId_DeletesOnlyThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second"));

        await Client.DeleteAsync(BucketName, key, new S3DeleteOptions { VersionId = first.VersionId });

        Assert.False(await Client.ExistsAsync(BucketName, key, first.VersionId));
        Assert.Equal("second", await ReadAsync(key));
    }

    [Fact]
    public async Task DeleteManyAsync_1500Keys_DeletesEveryOne()
    {
        var keys = Enumerable.Range(0, 1500).Select(i => $"many/{i:D4}.txt").ToList();
        await Parallel.ForEachAsync(keys, new ParallelOptions { MaxDegreeOfParallelism = 16 },
            async (key, _) => await Client.UploadAsync(BucketName, key, Content("x")));

        var result = await Client.DeleteManyAsync(BucketName, keys);

        Assert.Equal(keys.Order(), result.Deleted.Order());
        Assert.Empty(result.Failed);
        var left = new List<S3ObjectDetails>();
        await foreach (var item in Client.GetObjectsAsync(BucketName, "many/"))
            left.Add(item);
        Assert.Empty(left);
    }

    [Fact]
    public async Task DeleteManyAsync_SomeKeysMissing_CountsThemAsDeleted()
    {
        var existing = NewKey();
        var missing = NewKey();
        await Client.UploadAsync(BucketName, existing, Content("x"));

        var result = await Client.DeleteManyAsync(BucketName, [existing, missing]);

        Assert.Equal(new[] { existing, missing }.Order(), result.Deleted.Order());
        Assert.Empty(result.Failed);
    }

    [Fact]
    public async Task DeleteAsync_IfMatchCurrentETag_DeletesIt()
    {
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("x"));

        await Client.DeleteAsync(BucketName, key, new S3DeleteOptions { IfMatch = uploaded.ETag });

        Assert.False(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task DeleteManyAsync_VersionedBucket_AddsDeleteMarkersAndKeepsVersions()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("kept"));

        await Client.DeleteManyAsync(BucketName, [key]);

        Assert.False(await Client.ExistsAsync(BucketName, key));
        Assert.Equal("kept", await ReadAsync(key, uploaded.VersionId));
    }

    [Fact]
    public async Task DeleteManyAsync_BucketMissing_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DeleteManyAsync($"dactro-missing-{Guid.NewGuid():N}", [NewKey()]));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }
}
