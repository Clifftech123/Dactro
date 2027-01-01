using System.Net;
using System.Security.Cryptography;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientTransfersTests(AwsEmulator emulator) : S3BucketTestBase(emulator), IDisposable
{
    private const int Mebibyte = 1024 * 1024;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"dactro-it-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task UploadAsync_ContentAboveThreshold_UploadsInParts()
    {
        var key = NewKey();
        var content = Faker.Random.Bytes(12 * Mebibyte);
        var options = SmallParts(new S3UploadOptions());

        var uploaded = await Client.UploadAsync(BucketName, key, new MemoryStream(content), options);

        var attributes = await Client.GetAttributesAsync(BucketName, key);
        Assert.Equal(3, attributes.PartsCount);
        Assert.Equal(uploaded.ETag, attributes.ETag);
        Assert.Equal(SHA256.HashData(content), SHA256.HashData(await DownloadBytesAsync(key)));
    }

    [Fact]
    public async Task UploadAsync_ContentBelowThreshold_UploadsInOneRequest()
    {
        var key = NewKey();

        await Client.UploadAsync(BucketName, key, new MemoryStream(Faker.Random.Bytes(4 * Mebibyte)),
            SmallParts(new S3UploadOptions()));

        Assert.Null((await Client.GetAttributesAsync(BucketName, key)).PartsCount);
    }

    [Fact]
    public async Task UploadAsync_StreamOfUnknownLength_UploadsInParts()
    {
        var key = NewKey();
        var content = Faker.Random.Bytes(11 * Mebibyte);

        await Client.UploadAsync(BucketName, key, new ForwardOnlyStream(content), SmallParts(new S3UploadOptions()));

        Assert.Equal(3, (await Client.GetAttributesAsync(BucketName, key)).PartsCount);
        Assert.Equal(SHA256.HashData(content), SHA256.HashData(await DownloadBytesAsync(key)));
    }

    [Fact]
    public async Task UploadAsync_SmallStreamOfUnknownLength_StoresContent()
    {
        var key = NewKey();
        var content = Faker.Random.Bytes(1000);

        await Client.UploadAsync(BucketName, key, new ForwardOnlyStream(content));

        Assert.Equal(content, await DownloadBytesAsync(key));
    }

    [Fact]
    public async Task UploadAsync_InPartsWithOverwriteFalseOverExistingKey_ThrowsPreconditionFailedAndKeepsObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("first"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.UploadAsync(BucketName, key,
            new MemoryStream(Faker.Random.Bytes(6 * Mebibyte)), SmallParts(new S3UploadOptions { Overwrite = false })));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("first", await ReadAsync(key));
        Assert.Empty((await Sdk.ListMultipartUploadsAsync(BucketName)).MultipartUploads ?? []);
    }

    [Fact]
    public async Task UploadAsync_InPartsWithIfMatchOfCurrentObject_ReplacesIt()
    {
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        var content = Faker.Random.Bytes(6 * Mebibyte);

        await Client.UploadAsync(BucketName, key, new MemoryStream(content),
            SmallParts(new S3UploadOptions { IfMatch = first.ETag }));

        Assert.Equal(content, await DownloadBytesAsync(key));
    }

    [Fact]
    public async Task UploadAsync_InPartsWithHeadersMetadataTagsAndChecksum_StoresThem()
    {
        var key = NewKey();
        var options = SmallParts(new S3UploadOptions
        {
            ContentType = "application/octet-stream",
            CacheControl = "no-cache",
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256,
            StorageClass = S3StorageClass.StandardInfrequentAccess,
        });
        options.Metadata["source"] = "camera";
        options.Tags["kind"] = "video";

        await Client.UploadAsync(BucketName, key, new MemoryStream(Faker.Random.Bytes(6 * Mebibyte)), options);

        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal("application/octet-stream", properties.ContentType);
        Assert.Equal("no-cache", properties.CacheControl);
        Assert.Equal("camera", properties.Metadata["source"]);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, properties.StorageClass);
        var tags = await Sdk.GetObjectTaggingAsync(new GetObjectTaggingRequest { BucketName = BucketName, Key = key });
        Assert.Equal(("kind", "video"), (Assert.Single(tags.Tagging).Key, tags.Tagging[0].Value));
        Assert.True((await Client.GetAttributesAsync(BucketName, key)).Checksums.ContainsKey("SHA256"));
    }

    [Fact]
    public async Task DownloadToAsync_LargeObject_WritesTheSameBytes()
    {
        var key = NewKey();
        var content = Faker.Random.Bytes(12 * Mebibyte);
        await Sdk.PutObjectAsync(new PutObjectRequest { BucketName = BucketName, Key = key, InputStream = new MemoryStream(content) });
        var filePath = Path.Combine(_directory, "large.bin");
        Directory.CreateDirectory(_directory);
        var options = new S3DownloadToOptions();
        options.Transfer.PartSize = 5 * Mebibyte;

        await Client.DownloadToAsync(BucketName, key, filePath, options);

        Assert.Equal(SHA256.HashData(content), SHA256.HashData(await File.ReadAllBytesAsync(filePath)));
    }

    [Fact]
    public async Task DownloadToAsync_IfMatchOfOtherVersion_ThrowsPreconditionFailed()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));
        Directory.CreateDirectory(_directory);

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.DownloadToAsync(BucketName, key,
            Path.Combine(_directory, "x.txt"), new S3DownloadToOptions { IfMatch = "\"0000\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
    }

    [Fact]
    public async Task OpenReadAsync_LargeObject_ReadsTheSameBytes()
    {
        var key = NewKey();
        var content = Faker.Random.Bytes(12 * Mebibyte);
        await Sdk.PutObjectAsync(new PutObjectRequest { BucketName = BucketName, Key = key, InputStream = new MemoryStream(content) });
        var options = new S3OpenReadOptions();
        options.Transfer.PartSize = 5 * Mebibyte;

        await using var download = await Client.OpenReadAsync(BucketName, key, options);
        using var copy = new MemoryStream();
        await download.Content.CopyToAsync(copy);

        Assert.Equal(SHA256.HashData(content), SHA256.HashData(copy.ToArray()));
        Assert.NotNull(download.ETag);
    }

    [Fact]
    public async Task UploadDirectoryAsync_NestedFiles_UsesPrefixAndRelativePaths()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "sub"));
        await File.WriteAllTextAsync(Path.Combine(_directory, "a.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(_directory, "sub", "b.txt"), "b");
        await File.WriteAllTextAsync(Path.Combine(_directory, "skip.log"), "c");

        var uploaded = await Client.UploadDirectoryAsync(BucketName, _directory,
            new S3UploadDirectoryOptions { KeyPrefix = "backup/", SearchPattern = "*.txt" });

        Assert.Equal(2, uploaded);
        var keys = await Client.GetObjectsAsync(BucketName).Select(item => item.Key).OrderBy(k => k).ToListAsync();
        Assert.Equal(["backup/a.txt", "backup/sub/b.txt"], keys);
        Assert.Equal("b", await ReadAsync("backup/sub/b.txt"));
    }

    [Fact]
    public async Task UploadDirectoryAsync_NotRecursive_SkipsSubdirectories()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "sub"));
        await File.WriteAllTextAsync(Path.Combine(_directory, "a.txt"), "a");
        await File.WriteAllTextAsync(Path.Combine(_directory, "sub", "b.txt"), "b");

        var uploaded = await Client.UploadDirectoryAsync(BucketName, _directory,
            new S3UploadDirectoryOptions { Recursive = false });

        Assert.Equal(1, uploaded);
    }

    [Fact]
    public async Task DownloadDirectoryAsync_Prefix_WritesObjectsUnderTheDirectory()
    {
        await Client.UploadAsync(BucketName, "reports/2026/jan.csv", Content("jan"));
        await Client.UploadAsync(BucketName, "reports/2026/q1/feb.csv", Content("feb"));
        await Client.UploadAsync(BucketName, "reports/2026/q1/", Content(""));
        await Client.UploadAsync(BucketName, "other/mar.csv", Content("mar"));

        var downloaded = await Client.DownloadDirectoryAsync(BucketName, "reports/2026/", _directory);

        Assert.Equal(2, downloaded);
        Assert.Equal("jan", await File.ReadAllTextAsync(Path.Combine(_directory, "jan.csv")));
        Assert.Equal("feb", await File.ReadAllTextAsync(Path.Combine(_directory, "q1", "feb.csv")));
        Assert.False(File.Exists(Path.Combine(_directory, "mar.csv")));
    }

    [Fact]
    public async Task DownloadDirectoryAsync_KeyEqualToThePrefix_IsSkipped()
    {
        await Client.UploadAsync(BucketName, "exports", Content("no name under the prefix"));
        await Client.UploadAsync(BucketName, "exports/a.csv", Content("a"));

        var downloaded = await Client.DownloadDirectoryAsync(BucketName, "exports", _directory);

        Assert.Equal(1, downloaded);
        Assert.Equal("a", await File.ReadAllTextAsync(Path.Combine(_directory, "a.csv")));
    }

    [Fact]
    public async Task DownloadDirectoryAsync_KeyLeadingOutsideTheDirectory_ThrowsAndWritesNothingThere()
    {
        await Client.UploadAsync(BucketName, "in/../../escaped.txt", Content("bad"));
        var target = Path.Combine(_directory, "target");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Client.DownloadDirectoryAsync(BucketName, "in/", target));

        Assert.False(File.Exists(Path.Combine(_directory, "escaped.txt")));
    }

    [Fact]
    public async Task AbortMultipartUploadsAsync_UploadsStartedBefore_AreAborted()
    {
        var key = NewKey();
        await Sdk.InitiateMultipartUploadAsync(BucketName, key);

        await Client.AbortMultipartUploadsAsync(BucketName, DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Empty((await Sdk.ListMultipartUploadsAsync(BucketName)).MultipartUploads ?? []);
    }

    private static S3UploadOptions SmallParts(S3UploadOptions options)
    {
        options.Transfer.MultipartThreshold = 5 * Mebibyte;
        options.Transfer.PartSize = 5 * Mebibyte;
        return options;
    }

    private async Task<byte[]> DownloadBytesAsync(string key)
    {
        await using var download = await Client.DownloadAsync(BucketName, key);
        using var copy = new MemoryStream();
        await download.Content.CopyToAsync(copy);
        return copy.ToArray();
    }
}
