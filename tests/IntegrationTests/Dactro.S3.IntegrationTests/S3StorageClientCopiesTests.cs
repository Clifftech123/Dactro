using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientCopiesTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task CopyAsync_NoOptions_CopiesContentMetadataAndTags()
    {
        var (source, destination) = (NewKey(), NewKey());
        var options = new S3UploadOptions { ContentType = "text/csv" };
        options.Metadata["owner"] = "billing";
        options.Tags["team"] = "finance";
        await Client.UploadAsync(BucketName, source, Content("a,b"), options);

        await Client.CopyAsync(BucketName, source, BucketName, destination);

        var properties = await Client.GetPropertiesAsync(BucketName, destination);
        Assert.Equal("a,b", await ReadAsync(destination));
        Assert.Equal("text/csv", properties.ContentType);
        Assert.Equal("billing", properties.Metadata["owner"]);
        Assert.Equal(1, properties.TagCount);
        Assert.True(await Client.ExistsAsync(BucketName, source));
    }

    [Fact]
    public async Task CopyAsync_MetadataAndTagsGiven_ReplacesThem()
    {
        var (source, destination) = (NewKey(), NewKey());
        var upload = new S3UploadOptions();
        upload.Metadata["owner"] = "billing";
        upload.Tags["team"] = "finance";
        await Client.UploadAsync(BucketName, source, Content("x"), upload);
        var copy = new S3CopyOptions { ContentType = "text/plain" };
        copy.Metadata["owner"] = "legal";
        copy.Tags["team"] = "legal";

        await Client.CopyAsync(BucketName, source, BucketName, destination, copy);

        var properties = await Client.GetPropertiesAsync(BucketName, destination);
        Assert.Equal("legal", properties.Metadata["owner"]);
        Assert.Equal("text/plain", properties.ContentType);
        var tags = await Sdk.GetObjectTaggingAsync(new GetObjectTaggingRequest
        {
            BucketName = BucketName,
            Key = destination,
        });
        Assert.Equal("legal", Assert.Single(tags.Tagging).Value);
    }

    [Fact]
    public async Task CopyAsync_OtherBucket_CopiesThere()
    {
        var otherBucket = await CreateBucketAsync();
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("across"));

        await Client.CopyAsync(BucketName, key, otherBucket, key);

        Assert.True(await Client.ExistsAsync(otherBucket, key));
    }

    [Fact]
    public async Task CopyAsync_StorageClassGiven_AppliesIt()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));

        await Client.CopyAsync(BucketName, source, BucketName, destination,
            new S3CopyOptions { StorageClass = S3StorageClass.StandardInfrequentAccess });

        Assert.Equal(S3StorageClass.StandardInfrequentAccess,
            (await Client.GetPropertiesAsync(BucketName, destination)).StorageClass);
    }

    [Fact]
    public async Task CopyAsync_OverwriteOffAndDestinationExists_ThrowsPreconditionFailed()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("new"));
        await Client.UploadAsync(BucketName, destination, Content("keep"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CopyAsync(BucketName, source,
            BucketName, destination, new S3CopyOptions { Overwrite = false }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("keep", await ReadAsync(destination));
    }

    [Fact]
    public async Task CopyAsync_SourceIfMatchOtherETag_ThrowsPreconditionFailed()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CopyAsync(BucketName, source,
            BucketName, destination, new S3CopyOptions { SourceIfMatch = "\"not-the-etag\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.False(await Client.ExistsAsync(BucketName, destination));
    }

    [Fact]
    public async Task CopyAsync_SourceVersionId_CopiesThatVersion()
    {
        await EnableVersioningAsync();
        var (source, destination) = (NewKey(), NewKey());
        var first = await Client.UploadAsync(BucketName, source, Content("first"));
        await Client.UploadAsync(BucketName, source, Content("second"));

        var copied = await Client.CopyAsync(BucketName, source, BucketName, destination,
            new S3CopyOptions { SourceVersionId = first.VersionId });

        Assert.Equal("first", await ReadAsync(destination));
        Assert.Equal(first.VersionId, copied.SourceVersionId);
    }

    [Fact]
    public async Task MoveAsync_SourceExists_MovesIt()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("move me"));

        await Client.MoveAsync(BucketName, source, BucketName, destination);

        Assert.Equal("move me", await ReadAsync(destination));
        Assert.False(await Client.ExistsAsync(BucketName, source));
    }

    [Fact]
    public async Task MoveAsync_OtherBucket_MovesThere()
    {
        var otherBucket = await CreateBucketAsync();
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("across"));

        await Client.MoveAsync(BucketName, key, otherBucket, key);

        Assert.True(await Client.ExistsAsync(otherBucket, key));
        Assert.False(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task MoveAsync_SourceMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.MoveAsync(BucketName, NewKey(), BucketName, NewKey()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task SetMetadataAsync_ObjectExists_ReplacesMetadataAndKeepsEverythingElse()
    {
        var key = NewKey();
        var options = new S3UploadOptions
        {
            ContentType = "text/csv",
            CacheControl = "no-cache",
            ContentDisposition = "inline",
            StorageClass = S3StorageClass.StandardInfrequentAccess,
        };
        options.Metadata["owner"] = "billing";
        options.Metadata["region"] = "emea";
        await Client.UploadAsync(BucketName, key, Content("a,b"), options);

        await Client.SetMetadataAsync(BucketName, key, new Dictionary<string, string> { ["owner"] = "legal" });

        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(new Dictionary<string, string> { ["owner"] = "legal" }, properties.Metadata);
        Assert.Equal("text/csv", properties.ContentType);
        Assert.Equal("no-cache", properties.CacheControl);
        Assert.Equal("inline", properties.ContentDisposition);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, properties.StorageClass);
        Assert.Equal("a,b", await ReadAsync(key));
    }

    [Fact]
    public async Task CopyAsync_Encryption_AppliesIt()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));

        await Client.CopyAsync(BucketName, source, BucketName, destination,
            new S3CopyOptions { ServerSideEncryption = ServerSideEncryptionMethod.AWSKMS });

        Assert.Equal(ServerSideEncryptionMethod.AWSKMS,
            (await Client.GetPropertiesAsync(BucketName, destination)).ServerSideEncryption);
    }

    [Fact]
    public async Task CopyAsync_SourceIfMatchCurrentETag_Copies()
    {
        var (source, destination) = (NewKey(), NewKey());
        var uploaded = await Client.UploadAsync(BucketName, source, Content("x"));

        await Client.CopyAsync(BucketName, source, BucketName, destination,
            new S3CopyOptions { SourceIfMatch = uploaded.ETag });

        Assert.True(await Client.ExistsAsync(BucketName, destination));
    }

    [Fact]
    public async Task CopyAsync_OverwriteOffAndDestinationNew_Copies()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));

        await Client.CopyAsync(BucketName, source, BucketName, destination, new S3CopyOptions { Overwrite = false });

        Assert.True(await Client.ExistsAsync(BucketName, destination));
    }

    [Fact]
    public async Task CopyAsync_SourceMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.CopyAsync(BucketName, NewKey(), BucketName, NewKey()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task CopyAsync_DestinationBucketMissing_ThrowsNoSuchBucket()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.CopyAsync(BucketName, key, $"dactro-missing-{Guid.NewGuid():N}", key));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task CopyAsync_VersionedDestination_ReturnsNewVersionId()
    {
        await EnableVersioningAsync();
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));

        var copied = await Client.CopyAsync(BucketName, source, BucketName, destination);

        Assert.NotNull(copied.VersionId);
        Assert.False(string.IsNullOrEmpty(copied.ETag));
    }

    [Fact]
    public async Task MoveAsync_OverwriteOffAndDestinationExists_KeepsBothObjects()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("source"));
        await Client.UploadAsync(BucketName, destination, Content("destination"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.MoveAsync(BucketName, source,
            BucketName, destination, new S3CopyOptions { Overwrite = false }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("source", await ReadAsync(source));
        Assert.Equal("destination", await ReadAsync(destination));
    }

    [Fact]
    public async Task MoveAsync_SourceVersionId_MovesThatVersionAndDeletesIt()
    {
        await EnableVersioningAsync();
        var (source, destination) = (NewKey(), NewKey());
        var first = await Client.UploadAsync(BucketName, source, Content("first"));
        await Client.UploadAsync(BucketName, source, Content("second"));

        await Client.MoveAsync(BucketName, source, BucketName, destination,
            new S3CopyOptions { SourceVersionId = first.VersionId });

        Assert.Equal("first", await ReadAsync(destination));
        Assert.False(await Client.ExistsAsync(BucketName, source, first.VersionId));
        Assert.Equal("second", await ReadAsync(source));
    }

    [Fact]
    public async Task MoveAsync_MetadataGiven_ReplacesIt()
    {
        var (source, destination) = (NewKey(), NewKey());
        await Client.UploadAsync(BucketName, source, Content("x"));
        var options = new S3CopyOptions();
        options.Metadata["owner"] = "legal";

        await Client.MoveAsync(BucketName, source, BucketName, destination, options);

        Assert.Equal("legal", (await Client.GetPropertiesAsync(BucketName, destination)).Metadata["owner"]);
    }

    [Fact]
    public async Task SetMetadataAsync_EncryptedObject_KeepsEncryption()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"),
            new S3UploadOptions { ServerSideEncryption = ServerSideEncryptionMethod.AWSKMS });
        var before = await Client.GetPropertiesAsync(BucketName, key);

        await Client.SetMetadataAsync(BucketName, key, new Dictionary<string, string> { ["owner"] = "legal" });

        var after = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(ServerSideEncryptionMethod.AWSKMS, after.ServerSideEncryption);
        Assert.Equal(before.KmsKeyId, after.KmsKeyId);
    }

    [Fact]
    public async Task SetMetadataAsync_EmptyMetadata_RemovesAllMetadata()
    {
        var key = NewKey();
        var options = new S3UploadOptions();
        options.Metadata["owner"] = "billing";
        await Client.UploadAsync(BucketName, key, Content("x"), options);

        await Client.SetMetadataAsync(BucketName, key, new Dictionary<string, string>());

        Assert.Empty((await Client.GetPropertiesAsync(BucketName, key)).Metadata);
    }

    [Fact]
    public async Task SetMetadataAsync_VersionedBucket_CreatesNewVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("x"));

        var updated = await Client.SetMetadataAsync(BucketName, key,
            new Dictionary<string, string> { ["owner"] = "legal" });

        Assert.NotEqual(first.VersionId, updated.VersionId);
        Assert.Empty((await Client.GetPropertiesAsync(BucketName, key, first.VersionId)).Metadata);
    }

    [Fact]
    public async Task SetMetadataAsync_ObjectMissing_ThrowsNotFound()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.SetMetadataAsync(BucketName, NewKey(), new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task MoveAsync_DestinationIsSource_ThrowsAndKeepsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("only copy"));
        var options = new S3CopyOptions();
        options.Metadata["owner"] = "legal";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Client.MoveAsync(BucketName, key, BucketName, key, options));

        Assert.Equal("only copy", await ReadAsync(key));
    }

    [Fact]
    public async Task CopyAsync_SourceAboveThreshold_CopiesInPartsWithHeadersMetadataAndTags()
    {
        var source = NewKey();
        var content = Faker.Random.Bytes(12 * 1024 * 1024);
        var upload = new S3UploadOptions { ContentType = "video/mp4", CacheControl = "max-age=5" };
        upload.Metadata["camera"] = "front";
        upload.Tags["kind"] = "video";
        await Client.UploadAsync(BucketName, source, new MemoryStream(content), upload);
        var destination = NewKey();

        await Client.CopyAsync(BucketName, source, BucketName, destination, InParts(new S3CopyOptions()));

        await using var download = await Client.DownloadAsync(BucketName, destination);
        using var copy = new MemoryStream();
        await download.Content.CopyToAsync(copy);
        Assert.Equal(content, copy.ToArray());
        Assert.Equal("video/mp4", download.ContentType);
        Assert.Equal("max-age=5", download.CacheControl);
        Assert.Equal("front", download.Metadata["camera"]);
        Assert.Equal(3, (await Client.GetAttributesAsync(BucketName, destination)).PartsCount);
        var tags = await Sdk.GetObjectTaggingAsync(new GetObjectTaggingRequest { BucketName = BucketName, Key = destination });
        Assert.Equal(("kind", "video"), (Assert.Single(tags.Tagging).Key, tags.Tagging[0].Value));
    }

    [Fact]
    public async Task CopyAsync_InPartsWithReplacedMetadata_UsesTheNewMetadata()
    {
        var source = NewKey();
        await Client.UploadAsync(BucketName, source, new MemoryStream(Faker.Random.Bytes(6 * 1024 * 1024)),
            new S3UploadOptions { ContentType = "video/mp4" });
        var destination = NewKey();
        var options = InParts(new S3CopyOptions { ContentType = "application/octet-stream" });
        options.Metadata["stage"] = "archived";

        await Client.CopyAsync(BucketName, source, BucketName, destination, options);

        var properties = await Client.GetPropertiesAsync(BucketName, destination);
        Assert.Equal("application/octet-stream", properties.ContentType);
        Assert.Equal("archived", Assert.Single(properties.Metadata).Value);
    }

    [Fact]
    public async Task CopyAsync_InPartsWithStaleSourceIfMatch_ThrowsPreconditionFailedAndLeavesNoUpload()
    {
        var source = NewKey();
        await Client.UploadAsync(BucketName, source, new MemoryStream(Faker.Random.Bytes(6 * 1024 * 1024)));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CopyAsync(BucketName, source,
            BucketName, NewKey(), InParts(new S3CopyOptions { SourceIfMatch = "\"0000\"" })));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Empty(await Client.GetMultipartUploadsAsync(BucketName).ToListAsync());
    }

    [Fact]
    public async Task CopyAsync_InPartsWithOverwriteFalseOverExistingKey_ThrowsPreconditionFailedAndKeepsObject()
    {
        var source = NewKey();
        var destination = NewKey();
        await Client.UploadAsync(BucketName, source, new MemoryStream(Faker.Random.Bytes(6 * 1024 * 1024)));
        await Client.UploadAsync(BucketName, destination, Content("keep"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CopyAsync(BucketName, source,
            BucketName, destination, InParts(new S3CopyOptions { Overwrite = false })));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("keep", await ReadAsync(destination));
        Assert.Empty(await Client.GetMultipartUploadsAsync(BucketName).ToListAsync());
    }

    [Fact]
    public async Task MoveAsync_SourceAboveThreshold_CopiesInPartsAndDeletesTheSource()
    {
        var source = NewKey();
        var destination = NewKey();
        var content = Faker.Random.Bytes(6 * 1024 * 1024);
        await Client.UploadAsync(BucketName, source, new MemoryStream(content));

        await Client.MoveAsync(BucketName, source, BucketName, destination, InParts(new S3CopyOptions()));

        Assert.False(await Client.ExistsAsync(BucketName, source));
        Assert.Equal(content.Length, (await Client.GetPropertiesAsync(BucketName, destination)).ContentLength);
    }

    private static S3CopyOptions InParts(S3CopyOptions options)
    {
        options.Transfer.MultipartThreshold = 5 * 1024 * 1024;
        options.Transfer.PartSize = 5 * 1024 * 1024;
        return options;
    }
}
