using System.Net;
using Amazon.S3;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3BucketClientBucketsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task CreateAsync_NewName_CreatesABucketThatExists()
    {
        var name = NewBucketName();

        await Buckets.CreateAsync(name);

        Assert.True(await Buckets.ExistsAsync(name));
        Assert.Equal("us-east-1", await Buckets.GetRegionAsync(name));
    }

    [Fact]
    public async Task CreateAsync_Options_CreatesWithTagsObjectLockAndOwnership()
    {
        var name = NewBucketName(objectLock: true);
        var options = new S3CreateBucketOptions
        {
            ObjectLockEnabled = true,
            ObjectOwnership = ObjectOwnership.BucketOwnerPreferred,
        };
        options.Tags["team"] = "finance";

        await Buckets.CreateAsync(name, options);

        Assert.Equal("finance", (await Buckets.GetTagsAsync(name))["team"]);
        Assert.Equal(ObjectLockEnabled.Enabled, (await Buckets.GetObjectLockAsync(name))!.ObjectLockEnabled);
        Assert.Equal(VersionStatus.Enabled, (await Buckets.GetVersioningAsync(name)).Status);
        Assert.Equal(ObjectOwnership.BucketOwnerPreferred, await Buckets.GetObjectOwnershipAsync(name));
    }

    [Fact]
    public async Task CreateIfNotExistsAsync_CalledTwice_CreatesOnceAndKeepsTheObjects()
    {
        var name = NewBucketName();

        var first = await Buckets.CreateIfNotExistsAsync(name);
        await Client.UploadAsync(name, "kept.txt", Content("x"));
        var second = await Buckets.CreateIfNotExistsAsync(name);

        Assert.Equal((true, false), (first, second));
        Assert.True(await Client.ExistsAsync(name, "kept.txt"));
    }

    [Fact]
    public async Task ExistsAsync_MissingBucket_ReturnsFalse()
    {
        Assert.False(await Buckets.ExistsAsync(NewBucketName()));
    }

    [Fact]
    public async Task DeleteAsync_EmptyBucket_DeletesIt()
    {
        var name = NewBucketName();
        await Buckets.CreateAsync(name);

        await Buckets.DeleteAsync(name);

        Assert.False(await Buckets.ExistsAsync(name));
    }

    [Fact]
    public async Task DeleteAsync_MissingBucket_DoesNothing()
    {
        await Buckets.DeleteAsync(NewBucketName());
    }

    [Fact]
    public async Task DeleteAsync_BucketWithObjects_ThrowsBucketNotEmpty()
    {
        await Client.UploadAsync(BucketName, NewKey(), Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Buckets.DeleteAsync(BucketName));

        Assert.Equal((HttpStatusCode.Conflict, "BucketNotEmpty"), (error.StatusCode, error.ErrorCode));
    }

    [Fact]
    public async Task GetRegionAsync_MissingBucket_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Buckets.GetRegionAsync(NewBucketName()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task GetBucketsAsync_Prefix_ListsOnlyMatchingBucketsWithTheirDetails()
    {
        var prefix = $"dactro-it-{Guid.NewGuid():N}"[..20];
        var names = new[] { $"{prefix}-a", $"{prefix}-b" };
        foreach (var name in names)
        {
            TrackBucket(name);
            await Buckets.CreateAsync(name);
        }

        var buckets = await Buckets.GetBucketsAsync(prefix).ToListAsync();

        Assert.Equal(names, buckets.Select(bucket => bucket.Name));
        Assert.All(buckets, bucket => Assert.NotNull(bucket.CreationDate));
    }
}
