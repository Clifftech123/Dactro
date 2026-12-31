using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientPropertiesTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task GetPropertiesAsync_ObjectExists_ReturnsItsProperties()
    {
        var key = NewKey();
        var options = new S3UploadOptions { ContentType = "application/json", CacheControl = "no-cache" };
        options.Metadata["owner"] = "billing";
        options.Tags["team"] = "finance";
        var before = DateTimeOffset.UtcNow.AddMinutes(-1);
        var uploaded = await Client.UploadAsync(BucketName, key, Content("{}"), options);

        var properties = await Client.GetPropertiesAsync(BucketName, key);

        Assert.Equal(2, properties.ContentLength);
        Assert.Equal("application/json", properties.ContentType);
        Assert.Equal("no-cache", properties.CacheControl);
        Assert.Equal(uploaded.ETag, properties.ETag);
        Assert.Equal("billing", properties.Metadata["owner"]);
        Assert.Equal(1, properties.TagCount);
        Assert.InRange(properties.LastModified!.Value, before, DateTimeOffset.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task GetAttributesAsync_ObjectExists_ReturnsSizeETagAndChecksum()
    {
        var key = NewKey();
        var uploaded = await Client.UploadAsync(BucketName, key, Content("attributes"));

        var attributes = await Client.GetAttributesAsync(BucketName, key);

        Assert.Equal(10, attributes.Size);
        Assert.Equal(uploaded.ETag?.Trim('"'), attributes.ETag?.Trim('"'));
        Assert.NotEmpty(attributes.Checksums);
    }

    [Fact]
    public async Task ExistsAsync_ObjectExists_ReturnsTrue()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        Assert.True(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task ExistsAsync_ObjectMissing_ReturnsFalse() =>
        Assert.False(await Client.ExistsAsync(BucketName, NewKey()));

    [Fact]
    public async Task ExistsAsync_BucketMissing_ReturnsFalse() =>
        Assert.False(await Client.ExistsAsync($"dactro-missing-{Guid.NewGuid():N}", NewKey()));

    [Fact]
    public async Task ExistsAsync_OldVersionId_ReturnsTrueAfterOverwrite()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second"));

        Assert.True(await Client.ExistsAsync(BucketName, key, first.VersionId));
    }

    [Fact]
    public async Task GetPropertiesAsync_VersionId_ReturnsThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second-version"));

        var properties = await Client.GetPropertiesAsync(BucketName, key, first.VersionId);

        Assert.Equal(5, properties.ContentLength);
        Assert.Equal(first.VersionId, properties.VersionId);
    }

    [Fact]
    public async Task GetPropertiesAsync_ObjectMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.GetPropertiesAsync(BucketName, NewKey()));

        Assert.Equal(System.Net.HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task GetAttributesAsync_VersionId_ReturnsThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second-version"));

        var attributes = await Client.GetAttributesAsync(BucketName, key, first.VersionId);

        Assert.Equal(5, attributes.Size);
        Assert.Equal(first.VersionId, attributes.VersionId);
    }

    [Fact]
    public async Task GetAttributesAsync_StorageClass_IsReturned()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"),
            new S3UploadOptions { StorageClass = Amazon.S3.S3StorageClass.StandardInfrequentAccess });

        var attributes = await Client.GetAttributesAsync(BucketName, key);

        Assert.Equal(Amazon.S3.S3StorageClass.StandardInfrequentAccess, attributes.StorageClass);
    }

    [Fact]
    public async Task GetAttributesAsync_ObjectMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.GetAttributesAsync(BucketName, NewKey()));

        Assert.Equal(System.Net.HttpStatusCode.NotFound, error.StatusCode);
    }
}
