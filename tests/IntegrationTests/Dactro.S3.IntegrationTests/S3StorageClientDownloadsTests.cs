using System.Net;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientDownloadsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task DownloadAsync_Range_ReturnsOnlyThoseBytes()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("0123456789"));

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { Range = new S3ByteRange(2, 5) });

        Assert.Equal("2345", await new StreamReader(download.Content).ReadToEndAsync());
        Assert.Equal(4, download.ContentLength);
        Assert.Equal("bytes 2-5/10", download.ContentRange);
    }

    [Fact]
    public async Task DownloadAsync_RangePastTheEnd_StopsAtLastByte()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("0123456789"));

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { Range = new S3ByteRange(7, 1000) });

        Assert.Equal("789", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task DownloadAsync_IfNoneMatchCurrentETag_ThrowsNotModified()
    {
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DownloadAsync(BucketName, key, new S3DownloadOptions { IfNoneMatch = uploaded.ETag }));

        Assert.Equal(HttpStatusCode.NotModified, error.StatusCode);
    }

    [Fact]
    public async Task DownloadAsync_IfMatchOtherETag_ThrowsPreconditionFailed()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DownloadAsync(BucketName, key, new S3DownloadOptions { IfMatch = "\"not-the-etag\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
    }

    [Fact]
    public async Task DownloadAsync_IfModifiedSinceLastWrite_ThrowsNotModified()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));
        var lastModified = (await Client.GetPropertiesAsync(BucketName, key)).LastModified;

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfModifiedSince = lastModified }));

        Assert.Equal(HttpStatusCode.NotModified, error.StatusCode);
    }

    [Fact]
    public async Task DownloadAsync_IfUnmodifiedSinceInThePast_ThrowsPreconditionFailed()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfUnmodifiedSince = DateTimeOffset.UtcNow.AddDays(-1) }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
    }

    [Fact]
    public async Task DownloadAsync_VersionId_ReturnsThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second"));

        Assert.NotNull(first.VersionId);
        Assert.Equal("first", await ReadAsync(key, first.VersionId));
        Assert.Equal("second", await ReadAsync(key));
    }

    [Fact]
    public async Task DownloadAsync_ObjectMissing_ThrowsNoSuchKey()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadAsync(BucketName, NewKey()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Equal("NoSuchKey", error.ErrorCode);
        Assert.False(string.IsNullOrEmpty(error.RequestId));
    }

    [Fact]
    public async Task DownloadAsync_IfMatchCurrentETag_ReturnsObject()
    {
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("match"));

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfMatch = uploaded.ETag });

        Assert.Equal("match", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task DownloadAsync_IfNoneMatchOtherETag_ReturnsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("changed"));

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfNoneMatch = "\"an-older-etag\"" });

        Assert.Equal("changed", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task DownloadAsync_IfModifiedSinceBeforeLastWrite_ReturnsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("newer"));

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfModifiedSince = DateTimeOffset.UtcNow.AddDays(-1) });

        Assert.Equal("newer", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task DownloadAsync_IfUnmodifiedSinceAfterLastWrite_ReturnsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("stable"));
        var lastModified = (await Client.GetPropertiesAsync(BucketName, key)).LastModified;

        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { IfUnmodifiedSince = lastModified });

        Assert.Equal("stable", await new StreamReader(download.Content).ReadToEndAsync());
    }

    [Fact]
    public async Task DownloadAsync_ObjectExists_ReturnsItsDetails()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var options = new S3UploadOptions
        {
            StorageClass = Amazon.S3.S3StorageClass.StandardInfrequentAccess,
            ContentEncoding = "identity",
        };
        var uploaded = await Client.UploadAsync(BucketName, key, Content("details"), options);

        await using var download = await Client.DownloadAsync(BucketName, key);

        Assert.Equal(7, download.ContentLength);
        Assert.Equal(uploaded.VersionId, download.VersionId);
        Assert.Equal(Amazon.S3.S3StorageClass.StandardInfrequentAccess, download.StorageClass);
        Assert.Equal("identity", download.ContentEncoding);
        Assert.NotNull(download.LastModified);
        Assert.Null(download.ContentRange);
    }

    [Fact]
    public async Task DownloadAsync_BucketMissing_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.DownloadAsync($"dactro-missing-{Guid.NewGuid():N}", NewKey()));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task DownloadAsync_DeletedInVersionedBucket_ThrowsNotFound()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));
        await Client.DeleteAsync(BucketName, key);

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadAsync(BucketName, key));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }
}
