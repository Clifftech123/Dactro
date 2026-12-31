using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientListingTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task GetObjectsAsync_Prefix_ReturnsOnlyThoseObjectsInKeyOrder()
    {
        var keys = new[] { "reports/b.txt", "reports/a.txt", "reports/2026/c.txt" };
        foreach (var key in keys)
            await Client.UploadAsync(BucketName, key, Content("x"));
        await Client.UploadAsync(BucketName, "other/d.txt", Content("x"));

        var listed = await ListAsync("reports/");

        Assert.Equal(keys.Order(StringComparer.Ordinal), listed.Select(o => o.Key));
    }

    [Fact]
    public async Task GetObjectsAsync_MoreThanOnePage_ReturnsEveryObject()
    {
        // AWS returns up to 1,000 objects a page, so 1,050 needs a second page.
        var keys = Enumerable.Range(0, 1050).Select(i => $"paged/{i:D4}.txt").ToList();
        await Parallel.ForEachAsync(keys, new ParallelOptions { MaxDegreeOfParallelism = 16 },
            async (key, _) => await Client.UploadAsync(BucketName, key, Content("x")));

        var listed = await ListAsync("paged/");

        Assert.Equal(keys, listed.Select(o => o.Key));
    }

    [Fact]
    public async Task GetObjectsAsync_Object_ReturnsSizeETagAndLastModified()
    {
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("12345"));

        var item = Assert.Single(await ListAsync());

        Assert.Equal(key, item.Key);
        Assert.Equal(5, item.Size);
        Assert.Equal(uploaded.ETag, item.ETag);
        Assert.NotNull(item.LastModified);
    }

    [Fact]
    public async Task GetObjectsAsync_EmptyBucket_ReturnsNothing() =>
        Assert.Empty(await ListAsync());

    private async Task<List<S3ObjectDetails>> ListAsync(string? prefix = null)
    {
        var items = new List<S3ObjectDetails>();
        await foreach (var item in Client.GetObjectsAsync(BucketName, prefix))
            items.Add(item);
        return items;
    }

    [Fact]
    public async Task GetObjectsAsync_NoPrefix_ReturnsEveryObject()
    {
        var keys = new[] { "a.txt", "folder/b.txt", "folder/deep/c.txt" };
        foreach (var key in keys)
            await Client.UploadAsync(BucketName, key, Content("x"));

        var listed = await ListAsync();

        Assert.Equal(keys, listed.Select(o => o.Key));
    }

    [Fact]
    public async Task GetObjectsAsync_BucketMissing_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(async () =>
        {
            await foreach (var _ in Client.GetObjectsAsync($"dactro-missing-{Guid.NewGuid():N}"))
            {
            }
        });

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task GetObjectsAsync_CancelledAfterFirstPage_StopsReading()
    {
        var keys = Enumerable.Range(0, 1050).Select(i => $"cancel/{i:D4}.txt").ToList();
        await Parallel.ForEachAsync(keys, new ParallelOptions { MaxDegreeOfParallelism = 16 },
            async (key, _) => await Client.UploadAsync(BucketName, key, Content("x")));
        using var cancellation = new CancellationTokenSource();
        var read = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in Client.GetObjectsAsync(BucketName, "cancel/", cancellation.Token))
            {
                if (++read == 1000)
                    await cancellation.CancelAsync();
            }
        });

        Assert.Equal(1000, read);
    }

    [Fact]
    public async Task GetObjectsAsync_DeletedObject_IsNotListed()
    {
        var (kept, deleted) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, kept, Content("x"));
        await Client.UploadAsync(BucketName, deleted, Content("x"));
        await Client.DeleteAsync(BucketName, deleted);

        Assert.Equal([kept], (await ListAsync()).Select(o => o.Key));
    }
}
