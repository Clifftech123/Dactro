using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientMultipartUploadsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    private const int PartSize = 5 * 1024 * 1024;

    [Fact]
    public async Task CompleteMultipartUploadAsync_UploadedParts_JoinsThemWithMetadataAndChecksum()
    {
        var key = NewKey();
        var first = Faker.Random.Bytes(PartSize);
        var last = Faker.Random.Bytes(1000);
        var options = new S3MultipartUploadOptions
        {
            ContentType = "video/mp4",
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256,
        };
        options.Metadata["camera"] = "front";
        options.Tags["kind"] = "video";
        var upload = await Client.StartMultipartUploadAsync(BucketName, key, options);

        var part1 = await Client.UploadPartAsync(upload, 1, new MemoryStream(first));
        var part2 = await Client.UploadPartAsync(upload, 2, new MemoryStream(last));
        var result = await Client.CompleteMultipartUploadAsync(upload, [part2, part1]);

        Assert.Contains("SHA256", part1.Checksums.Keys);
        Assert.Equal(first.Concat(last).ToArray(), await DownloadBytesAsync(key));
        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(result.ETag, properties.ETag);
        Assert.Equal("video/mp4", properties.ContentType);
        Assert.Equal("front", properties.Metadata["camera"]);
        Assert.Equal(2, (await Client.GetAttributesAsync(BucketName, key)).PartsCount);
        var tags = await Sdk.GetObjectTaggingAsync(new GetObjectTaggingRequest { BucketName = BucketName, Key = key });
        Assert.Equal("video", Assert.Single(tags.Tagging).Value);
    }

    [Fact]
    public async Task GetPartsAsync_StoredParts_CanCompleteTheUploadLater()
    {
        var key = NewKey();
        var started = await Client.StartMultipartUploadAsync(BucketName, key);
        await Client.UploadPartAsync(started, 1, new MemoryStream(Faker.Random.Bytes(PartSize)));
        await Client.UploadPartAsync(started, 2, new MemoryStream(Faker.Random.Bytes(10)));
        // Another process continues from the IDs alone.
        var resumed = new S3MultipartUpload(BucketName, key, started.UploadId);

        var parts = await Client.GetPartsAsync(resumed).ToListAsync();
        await Client.CompleteMultipartUploadAsync(resumed,
            parts.Select(part => new S3UploadedPart(part.PartNumber, part.ETag) { Checksums = part.Checksums }));

        Assert.Equal([1, 2], parts.Select(part => part.PartNumber));
        Assert.Equal([PartSize, 10L], parts.Select(part => part.Size));
        Assert.Equal(PartSize + 10, (await Client.GetPropertiesAsync(BucketName, key)).ContentLength);
    }

    [Fact]
    public async Task CopyPartAsync_RangesOfAnObject_BuildsTheObjectFromThem()
    {
        var source = NewKey();
        var content = Faker.Random.Bytes(PartSize + 500);
        await Client.UploadAsync(BucketName, source, new MemoryStream(content));
        var properties = await Client.GetPropertiesAsync(BucketName, source);
        var upload = await Client.StartMultipartUploadAsync(BucketName, NewKey());

        var part1 = await Client.CopyPartAsync(upload, 1, BucketName, source, new S3CopyPartOptions
        {
            Range = new S3ByteRange(0, PartSize - 1),
            SourceIfMatch = properties.ETag,
        });
        var part2 = await Client.CopyPartAsync(upload, 2, BucketName, source, new S3CopyPartOptions
        {
            Range = new S3ByteRange(PartSize, content.Length - 1),
        });
        await Client.CompleteMultipartUploadAsync(upload, [part1, part2]);

        Assert.Equal(content, await DownloadBytesAsync(upload.Key));
    }

    [Fact]
    public async Task CopyPartAsync_SourceChanged_ThrowsPreconditionFailed()
    {
        var source = NewKey();
        await Client.UploadAsync(BucketName, source, Content("x"));
        var upload = await Client.StartMultipartUploadAsync(BucketName, NewKey());

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CopyPartAsync(upload, 1, BucketName,
            source, new S3CopyPartOptions { SourceIfMatch = "\"0000\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_OverwriteFalseOverExistingKey_ThrowsPreconditionFailed()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("first"));
        var upload = await Client.StartMultipartUploadAsync(BucketName, key);
        var part = await Client.UploadPartAsync(upload, 1, Content("second"));

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Client.CompleteMultipartUploadAsync(upload,
            [part], new S3CompleteMultipartUploadOptions { Overwrite = false }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("first", await ReadAsync(key));
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_OpenUpload_RemovesItAndIgnoresASecondAbort()
    {
        var upload = await Client.StartMultipartUploadAsync(BucketName, NewKey());
        await Client.UploadPartAsync(upload, 1, Content("x"));

        await Client.AbortMultipartUploadAsync(upload);
        await Client.AbortMultipartUploadAsync(upload);

        Assert.Empty(await Client.GetMultipartUploadsAsync(BucketName).ToListAsync());
    }

    [Fact]
    public async Task GetMultipartUploadsAsync_Prefix_ListsOpenUploadsUnderIt()
    {
        var video = await Client.StartMultipartUploadAsync(BucketName, "videos/a.mp4",
            new S3MultipartUploadOptions { StorageClass = S3StorageClass.StandardInfrequentAccess });
        await Client.StartMultipartUploadAsync(BucketName, "images/b.png");

        var uploads = await Client.GetMultipartUploadsAsync(BucketName, "videos/").ToListAsync();

        var listed = Assert.Single(uploads);
        Assert.Equal((video.Key, video.UploadId), (listed.Key, listed.UploadId));
        Assert.NotNull(listed.Initiated);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, listed.StorageClass);
    }

    [Fact]
    public async Task GenerateUploadPartUrlAsync_PutWithoutCredentials_UploadsThePart()
    {
        var key = NewKey();
        var upload = await Client.StartMultipartUploadAsync(BucketName, key);
        var url = await Client.GenerateUploadPartUrlAsync(upload, 1, TimeSpan.FromMinutes(5));
        using var http = Emulator.CreateHttpClient();

        using var response = await http.PutAsync(url, new StringContent("from a browser"));
        response.EnsureSuccessStatusCode();
        await Client.CompleteMultipartUploadAsync(upload, [new S3UploadedPart(1, response.Headers.ETag!.Tag)]);

        Assert.Equal("from a browser", await ReadAsync(key));
    }

    private async Task<byte[]> DownloadBytesAsync(string key)
    {
        await using var download = await Client.DownloadAsync(BucketName, key);
        using var copy = new MemoryStream();
        await download.Content.CopyToAsync(copy);
        return copy.ToArray();
    }
}
