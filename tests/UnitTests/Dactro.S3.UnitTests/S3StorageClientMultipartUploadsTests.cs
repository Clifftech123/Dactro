using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientMultipartUploadsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(9009);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientMultipartUploadsTests() => _client = new S3StorageClient(_sdk.Object);

    private S3MultipartUpload NewUpload(ChecksumAlgorithm? algorithm = null) =>
        new(_faker.BucketName(), _faker.Key(), _faker.Random.AlphaNumeric(20)) { ChecksumAlgorithm = algorithm };

    [Fact]
    public async Task StartMultipartUploadAsync_Options_StartsUploadWithThem()
    {
        var (bucket, key) = (_faker.BucketName(), _faker.Key());
        InitiateMultipartUploadRequest? sent = null;
        _sdk.Setup(s => s.InitiateMultipartUploadAsync(It.IsAny<InitiateMultipartUploadRequest>(),
                CancellationToken.None))
            .Callback<InitiateMultipartUploadRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new InitiateMultipartUploadResponse { UploadId = "upload-1" });
        var options = new S3MultipartUploadOptions
        {
            ContentType = "video/mp4",
            CacheControl = "no-cache",
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256,
            StorageClass = S3StorageClass.IntelligentTiering,
        };
        options.Metadata["camera"] = "front";
        options.Tags["kind"] = "video";

        var upload = await _client.StartMultipartUploadAsync(bucket, key, options);

        Assert.Equal(new S3MultipartUpload(bucket, key, "upload-1") { ChecksumAlgorithm = ChecksumAlgorithm.SHA256 },
            upload);
        Assert.Equal((bucket, key, "video/mp4"), (sent!.BucketName, sent.Key, sent.ContentType));
        Assert.Equal("no-cache", sent.Headers.CacheControl);
        Assert.Equal(ChecksumAlgorithm.SHA256, sent.ChecksumAlgorithm);
        Assert.Equal(S3StorageClass.IntelligentTiering, sent.StorageClass);
        Assert.Equal("front", sent.Metadata["camera"]);
        Assert.Equal("video", Assert.Single(sent.TagSet).Value);
    }

    [Fact]
    public async Task StartMultipartUploadAsync_ElevenTags_ThrowsArgumentException()
    {
        var options = new S3MultipartUploadOptions();
        for (var i = 0; i < 11; i++)
            options.Tags[$"tag{i}"] = "x";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.StartMultipartUploadAsync(_faker.BucketName(), _faker.Key(), options));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadPartAsync_Part_SendsItWithTheUploadsChecksumAlgorithm()
    {
        var upload = NewUpload(ChecksumAlgorithm.SHA256);
        UploadPartRequest? sent = null;
        _sdk.Setup(s => s.UploadPartAsync(It.IsAny<UploadPartRequest>(), CancellationToken.None))
            .Callback<UploadPartRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new UploadPartResponse { ETag = "\"p3\"", ChecksumSHA256 = "c2hh" });
        using var content = new MemoryStream(_faker.Random.Bytes(10));

        var part = await _client.UploadPartAsync(upload, 3, content);

        Assert.Equal((3, "\"p3\""), (part.PartNumber, part.ETag));
        Assert.Equal("c2hh", part.Checksums["SHA256"]);
        Assert.Equal((upload.BucketName, upload.Key, upload.UploadId), (sent!.BucketName, sent.Key, sent.UploadId));
        Assert.Equal(3, sent.PartNumber);
        Assert.Same(content, sent.InputStream);
        Assert.Equal(ChecksumAlgorithm.SHA256, sent.ChecksumAlgorithm);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10_001)]
    public async Task UploadPartAsync_PartNumberOutOfRange_ThrowsArgumentOutOfRangeException(int partNumber)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _client.UploadPartAsync(NewUpload(), partNumber, new MemoryStream()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadPartAsync_StreamThatCannotSeek_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadPartAsync(NewUpload(), 1, new ForwardOnlyStream(_faker.Random.Bytes(8))));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadPartAsync_UploadWithoutId_ThrowsArgumentException()
    {
        var upload = new S3MultipartUpload(_faker.BucketName(), _faker.Key(), " ");

        await Assert.ThrowsAsync<ArgumentException>(() => _client.UploadPartAsync(upload, 1, new MemoryStream()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CopyPartAsync_RangeVersionAndCondition_AreSent()
    {
        var upload = NewUpload();
        CopyPartRequest? sent = null;
        _sdk.Setup(s => s.CopyPartAsync(It.IsAny<CopyPartRequest>(), CancellationToken.None))
            .Callback<CopyPartRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CopyPartResponse { ETag = "\"c1\"" });

        var part = await _client.CopyPartAsync(upload, 1, "source-bucket", "source.bin", new S3CopyPartOptions
        {
            Range = new S3ByteRange(0, 99),
            SourceVersionId = "v4",
            SourceIfMatch = "\"src\"",
        });

        Assert.Equal((1, "\"c1\""), (part.PartNumber, part.ETag));
        Assert.Equal(("source-bucket", "source.bin", "v4"), (sent!.SourceBucket, sent.SourceKey, sent.SourceVersionId));
        Assert.Equal((upload.BucketName, upload.Key), (sent.DestinationBucket, sent.DestinationKey));
        Assert.Equal((0L, 99L), (sent.FirstByte, sent.LastByte));
        Assert.Equal("\"src\"", Assert.Single(sent.ETagToMatch));
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_PartsOutOfOrder_SendsThemInOrderWithChecksums()
    {
        var upload = NewUpload(ChecksumAlgorithm.SHA256);
        CompleteMultipartUploadRequest? sent = null;
        _sdk.Setup(s => s.CompleteMultipartUploadAsync(It.IsAny<CompleteMultipartUploadRequest>(),
                CancellationToken.None))
            .Callback<CompleteMultipartUploadRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CompleteMultipartUploadResponse { ETag = "\"all-2\"", VersionId = "v9" });
        var second = new S3UploadedPart(2, "\"p2\"")
        {
            Checksums = new Dictionary<string, string> { ["SHA256"] = "Mg==" },
        };
        var first = new S3UploadedPart(1, "\"p1\"")
        {
            Checksums = new Dictionary<string, string> { ["SHA256"] = "MQ==" },
        };

        var result = await _client.CompleteMultipartUploadAsync(upload, [second, first],
            new S3CompleteMultipartUploadOptions { Overwrite = false });

        Assert.Equal(new S3UploadResult("\"all-2\"", "v9"), result);
        Assert.Equal([1, 2], sent!.PartETags.Select(part => part.PartNumber ?? 0));
        Assert.Equal(["MQ==", "Mg=="], sent.PartETags.Select(part => part.ChecksumSHA256));
        Assert.Equal("*", sent.IfNoneMatch);
        Assert.Equal(upload.UploadId, sent.UploadId);
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_SamePartTwice_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CompleteMultipartUploadAsync(NewUpload(),
            [new S3UploadedPart(1, "\"a\""), new S3UploadedPart(1, "\"b\"")]));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_NoParts_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CompleteMultipartUploadAsync(NewUpload(), []));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task CompleteMultipartUploadAsync_OverwriteFalseWithIfMatch_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.CompleteMultipartUploadAsync(NewUpload(),
            [new S3UploadedPart(1, "\"a\"")],
            new S3CompleteMultipartUploadOptions { Overwrite = false, IfMatch = "\"x\"" }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_UploadAlreadyGone_DoesNothing()
    {
        _sdk.Setup(s => s.AbortMultipartUploadAsync(It.IsAny<AbortMultipartUploadRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("gone") { StatusCode = HttpStatusCode.NotFound, ErrorCode = "NoSuchUpload" });

        await _client.AbortMultipartUploadAsync(NewUpload());
    }

    [Fact]
    public async Task AbortMultipartUploadAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.AbortMultipartUploadAsync(It.IsAny<AbortMultipartUploadRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("denied") { StatusCode = HttpStatusCode.Forbidden, ErrorCode = "AccessDenied" });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.AbortMultipartUploadAsync(NewUpload()));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task GetPartsAsync_TwoPages_ReturnsEveryPart()
    {
        var markers = new List<string?>();
        _sdk.Setup(s => s.ListPartsAsync(It.IsAny<ListPartsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ListPartsRequest, CancellationToken>((request, _) => markers.Add(request.PartNumberMarker))
            .ReturnsAsync(() => markers.Count == 1
                ? new ListPartsResponse
                {
                    Parts = [new PartDetail { PartNumber = 1, ETag = "\"p1\"", Size = 5 }],
                    IsTruncated = true,
                    NextPartNumberMarker = 1,
                }
                : new ListPartsResponse
                {
                    Parts = [new PartDetail { PartNumber = 2, ETag = "\"p2\"", Size = 3, ChecksumCRC32 = "AAAAAA==" }],
                    IsTruncated = false,
                });

        var parts = await _client.GetPartsAsync(NewUpload()).ToListAsync();

        Assert.Equal([null, "1"], markers);
        Assert.Equal([1, 2], parts.Select(part => part.PartNumber));
        Assert.Equal([5L, 3L], parts.Select(part => part.Size));
        Assert.Equal("AAAAAA==", parts[1].Checksums["CRC32"]);
    }

    [Fact]
    public async Task GetMultipartUploadsAsync_TwoPages_ReturnsEveryUploadWithItsDetails()
    {
        var bucket = _faker.BucketName();
        var initiated = new DateTime(2026, 5, 1, 8, 0, 0, DateTimeKind.Utc);
        var requests = new List<(string?, string?)>();
        _sdk.Setup(s => s.ListMultipartUploadsAsync(It.IsAny<ListMultipartUploadsRequest>(),
                It.IsAny<CancellationToken>()))
            .Callback<ListMultipartUploadsRequest, CancellationToken>((request, _) =>
                requests.Add((request.KeyMarker, request.UploadIdMarker)))
            .ReturnsAsync(() => requests.Count == 1
                ? new ListMultipartUploadsResponse
                {
                    MultipartUploads = [new MultipartUpload { Key = "a", UploadId = "u1", Initiated = initiated }],
                    IsTruncated = true,
                    NextKeyMarker = "a",
                    NextUploadIdMarker = "u1",
                }
                : new ListMultipartUploadsResponse
                {
                    MultipartUploads =
                    [
                        new MultipartUpload { Key = "b", UploadId = "u2", StorageClass = S3StorageClass.Standard },
                    ],
                    IsTruncated = false,
                });

        var uploads = await _client.GetMultipartUploadsAsync(bucket, "videos/").ToListAsync();

        Assert.Equal([(null, null), ("a", "u1")], requests);
        Assert.Equal([("a", "u1"), ("b", "u2")], uploads.Select(upload => (upload.Key, upload.UploadId)));
        Assert.All(uploads, upload => Assert.Equal(bucket, upload.BucketName));
        Assert.Equal(new DateTimeOffset(initiated), uploads[0].Initiated);
        Assert.Equal(S3StorageClass.Standard, uploads[1].StorageClass);
    }

    [Fact]
    public async Task GenerateUploadPartUrlAsync_Part_SignsPutForThatPart()
    {
        var upload = NewUpload();
        GetPreSignedUrlRequest? sent = null;
        _sdk.Setup(s => s.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>()))
            .Callback<GetPreSignedUrlRequest>(request => sent = request)
            .ReturnsAsync("https://synthetic.example/part?partNumber=7");

        var url = await _client.GenerateUploadPartUrlAsync(upload, 7, TimeSpan.FromMinutes(10));

        Assert.Equal("https://synthetic.example/part?partNumber=7", url.OriginalString);
        Assert.Equal(HttpVerb.PUT, sent!.Verb);
        Assert.Equal((upload.UploadId, 7), (sent.UploadId, sent.PartNumber));
    }
}
