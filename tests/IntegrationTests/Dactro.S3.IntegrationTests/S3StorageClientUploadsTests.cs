using System.Net;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientUploadsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    [Fact]
    public async Task UploadAsync_HeadersMetadataAndTags_StoresThemWithTheObject()
    {
        var key = NewKey();
        var text = Faker.Lorem.Paragraph();
        var options = new S3UploadOptions
        {
            ContentType = "text/plain",
            CacheControl = "max-age=60",
            ContentDisposition = "attachment; filename=\"notes.txt\"",
            ContentLanguage = "en-GB",
        };
        options.Metadata["owner"] = "billing";
        options.Tags["team"] = "finance";

        var uploaded = await Client.UploadAsync(BucketName, key, Content(text), options);

        await using var download = await Client.DownloadAsync(BucketName, key);
        Assert.Equal(text, await new StreamReader(download.Content).ReadToEndAsync());
        Assert.Equal(uploaded.ETag, download.ETag);
        Assert.Equal("text/plain", download.ContentType);
        Assert.Equal("max-age=60", download.CacheControl);
        Assert.Equal("attachment; filename=\"notes.txt\"", download.ContentDisposition);
        Assert.Equal("billing", download.Metadata["owner"]);
        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal("en-GB", properties.ContentLanguage);
        var tags = await Sdk.GetObjectTaggingAsync(new GetObjectTaggingRequest { BucketName = BucketName, Key = key });
        Assert.Equal(("team", "finance"), (Assert.Single(tags.Tagging).Key, tags.Tagging[0].Value));
    }

    [Fact]
    public async Task UploadAsync_StorageClassAndEncryption_AreApplied()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content("x"), new S3UploadOptions
        {
            StorageClass = S3StorageClass.StandardInfrequentAccess,
            ServerSideEncryption = ServerSideEncryptionMethod.AES256,
        });

        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, properties.StorageClass);
        Assert.Equal(ServerSideEncryptionMethod.AES256, properties.ServerSideEncryption);
    }

    [Fact]
    public async Task UploadAsync_Sha256Checksum_IsStored()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content("checked"),
            new S3UploadOptions { ChecksumAlgorithm = ChecksumAlgorithm.SHA256 });

        var attributes = await Client.GetAttributesAsync(BucketName, key);
        Assert.True(attributes.Checksums.ContainsKey("SHA256"));
    }

    [Fact]
    public async Task UploadAsync_OverwriteOffAndKeyExists_ThrowsPreconditionFailedAndKeepsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("first"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UploadAsync(BucketName, key, Content("second"), new S3UploadOptions { Overwrite = false }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("first", await ReadAsync(key));
    }

    [Fact]
    public async Task UploadAsync_OverwriteOffAndKeyNew_CreatesObject()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content("new"), new S3UploadOptions { Overwrite = false });

        Assert.Equal("new", await ReadAsync(key));
    }

    [Fact]
    public async Task UploadAsync_IfMatchCurrentETag_ReplacesObject()
    {
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));

        await Client.UploadAsync(BucketName, key, Content("second"), new S3UploadOptions { IfMatch = first.ETag });

        Assert.Equal("second", await ReadAsync(key));
    }

    [Fact]
    public async Task UploadAsync_IfMatchOldETag_ThrowsPreconditionFailedAndKeepsNewerWrite()
    {
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UploadAsync(BucketName, key, Content("third"), new S3UploadOptions { IfMatch = first.ETag }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("second", await ReadAsync(key));
    }

    [Fact]
    public async Task UploadAsync_EmptyContent_CreatesEmptyObject()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, new MemoryStream());

        Assert.Equal(0, (await Client.GetPropertiesAsync(BucketName, key)).ContentLength);
    }

    [Fact]
    public async Task UploadAsync_StreamPositionAfterStart_UploadsFromThatPosition()
    {
        var key = NewKey();
        using var content = Content("skip-keep");
        content.Position = 5;

        await Client.UploadAsync(BucketName, key, content);

        Assert.Equal("keep", await ReadAsync(key));
        Assert.True(content.CanRead);
    }

    [Fact]
    public async Task UploadAsync_KeyOf1024BytesWithNonAsciiCharacters_RoundTrips()
    {
        // 2-byte UTF-8 characters, spaces and a path, 1,024 bytes in all.
        var key = "dossiers/" + new string('é', 506) + " ab";
        Assert.Equal(1024, Encoding.UTF8.GetByteCount(key));

        await Client.UploadAsync(BucketName, key, Content("unicode"));

        Assert.Equal("unicode", await ReadAsync(key));
    }

    [Fact]
    public async Task UploadAsync_MissingBucket_ThrowsNoSuchBucket()
    {
        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UploadAsync($"dactro-missing-{Guid.NewGuid():N}", NewKey(), Content("x")));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task UploadAsync_ContentEncoding_IsReturnedOnDownload()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content("x"), new S3UploadOptions { ContentEncoding = "identity" });

        await using var download = await Client.DownloadAsync(BucketName, key);
        Assert.Equal("identity", download.ContentEncoding);
    }

    [Fact]
    public async Task UploadAsync_AwsKmsWithoutKey_UsesTheAwsManagedKey()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content("secret"),
            new S3UploadOptions { ServerSideEncryption = ServerSideEncryptionMethod.AWSKMS });

        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(ServerSideEncryptionMethod.AWSKMS, properties.ServerSideEncryption);
        Assert.False(string.IsNullOrEmpty(properties.KmsKeyId));
        Assert.Equal("secret", await ReadAsync(key));
    }

    [Theory]
    [InlineData("CRC32")]
    [InlineData("CRC32C")]
    [InlineData("CRC64NVME")]
    [InlineData("SHA1")]
    [InlineData("SHA256")]
    public async Task UploadAsync_ChecksumAlgorithm_StoresThatChecksum(string algorithm)
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, Content(Faker.Lorem.Sentence()),
            new S3UploadOptions { ChecksumAlgorithm = ChecksumAlgorithm.FindValue(algorithm) });

        var attributes = await Client.GetAttributesAsync(BucketName, key);
        Assert.True(attributes.Checksums.ContainsKey(algorithm));
    }

    [Fact]
    public async Task UploadAsync_UnversionedBucket_ReturnsNoVersionId()
    {
        var result = await Client.UploadAsync(BucketName, NewKey(), Content("x"));

        Assert.Null(result.VersionId);
        Assert.False(string.IsNullOrEmpty(result.ETag));
    }

    [Fact]
    public async Task UploadAsync_VersionedBucket_ReturnsANewVersionIdEachTime()
    {
        await EnableVersioningAsync();
        var key = NewKey();

        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        var second = await Client.UploadAsync(BucketName, key, Content("second"));

        Assert.NotNull(first.VersionId);
        Assert.NotEqual(first.VersionId, second.VersionId);
    }

    [Fact]
    public async Task UploadAsync_TenTags_StoresAllOfThem()
    {
        var key = NewKey();
        var options = new S3UploadOptions();
        for (var i = 0; i < 10; i++)
            options.Tags[$"tag{i}"] = Faker.Random.AlphaNumeric(8);

        await Client.UploadAsync(BucketName, key, Content("x"), options);

        Assert.Equal(10, (await Client.GetPropertiesAsync(BucketName, key)).TagCount);
    }

    [Fact]
    public async Task UploadAsync_MetadataOverTwoKilobytes_ThrowsAwsServiceException()
    {
        var options = new S3UploadOptions();
        options.Metadata["large"] = new string('m', 2100);

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            Client.UploadAsync(BucketName, NewKey(), Content("x"), options));

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, error.StatusCode);
    }
}
