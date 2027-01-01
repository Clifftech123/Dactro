using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientUploadsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3001);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientUploadsTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task UploadAsync_AllOptions_SendsThemAndReturnsResult()
    {
        var bucket = _faker.BucketName();
        var key = _faker.Key();
        var etag = $"\"{_faker.Random.Hexadecimal(32, "")}\"";
        using var content = new MemoryStream(_faker.Random.Bytes(64)) { Position = 8 };
        using var cancellation = new CancellationTokenSource();
        PutObjectRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), cancellation.Token))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse { ETag = etag, VersionId = "v1" });

        var options = new S3UploadOptions
        {
            ContentType = "text/plain",
            CacheControl = "max-age=60",
            ContentDisposition = "attachment; filename=\"a.txt\"",
            ContentEncoding = "gzip",
            ContentLanguage = "en-GB",
            StorageClass = S3StorageClass.StandardInfrequentAccess,
            ServerSideEncryption = ServerSideEncryptionMethod.AWSKMS,
            KmsKeyId = "synthetic-key",
            ChecksumAlgorithm = ChecksumAlgorithm.SHA256,
        };
        options.Metadata["owner"] = "billing";
        options.Tags["team"] = "finance";

        var result = await _client.UploadAsync(bucket, key, content, options, cancellation.Token);

        Assert.Equal(new S3UploadResult(etag, "v1"), result);
        Assert.NotNull(sent);
        Assert.Equal(bucket, sent.BucketName);
        Assert.Equal(key, sent.Key);
        Assert.Same(content, sent.InputStream);
        Assert.Equal("text/plain", sent.ContentType);
        Assert.Equal("max-age=60", sent.Headers.CacheControl);
        Assert.Equal("attachment; filename=\"a.txt\"", sent.Headers.ContentDisposition);
        Assert.Equal("gzip", sent.Headers.ContentEncoding);
        Assert.Equal("en-GB", sent.Headers.ContentLanguage);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, sent.StorageClass);
        Assert.Equal(ServerSideEncryptionMethod.AWSKMS, sent.ServerSideEncryptionMethod);
        Assert.Equal("synthetic-key", sent.ServerSideEncryptionKeyManagementServiceKeyId);
        Assert.Equal(ChecksumAlgorithm.SHA256, sent.ChecksumAlgorithm);
        Assert.Equal("billing", sent.Metadata["owner"]);
        var tag = Assert.Single(sent.TagSet);
        Assert.Equal(("team", "finance"), (tag.Key, tag.Value));
        Assert.False(sent.AutoCloseStream);
        Assert.False(sent.AutoResetStreamPosition);
        Assert.Null(sent.IfNoneMatch);
        Assert.True(content.CanRead);
        Assert.Equal(8, content.Position);
    }

    [Fact]
    public async Task UploadAsync_OverwriteOff_SendsIfNoneMatchStar()
    {
        PutObjectRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(),
            new S3UploadOptions { Overwrite = false });

        Assert.Equal("*", sent!.IfNoneMatch);
    }

    [Fact]
    public async Task UploadAsync_IfMatch_SendsIfMatch()
    {
        PutObjectRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(),
            new S3UploadOptions { IfMatch = "\"v1\"" });

        Assert.Equal("\"v1\"", sent!.IfMatch);
        Assert.Null(sent.IfNoneMatch);
    }

    [Fact]
    public async Task UploadAsync_OverwriteOffWithIfMatch_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.UploadAsync(_faker.BucketName(), _faker.Key(),
            new MemoryStream(), new S3UploadOptions { Overwrite = false, IfMatch = "\"v1\"" }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_MoreThan10Tags_ThrowsArgumentException()
    {
        var options = new S3UploadOptions();
        for (var i = 0; i < 11; i++)
            options.Tags[$"tag{i}"] = _faker.Random.Word();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), options));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(129, 1)]
    [InlineData(1, 257)]
    [InlineData(0, 1)]
    public async Task UploadAsync_TagOutsideLimits_ThrowsArgumentException(int keyLength, int valueLength)
    {
        var options = new S3UploadOptions();
        options.Tags[new string('k', keyLength)] = new string('v', valueLength);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), options));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_128CharacterEmojiTagKey_IsAccepted()
    {
        // 128 emoji are 128 characters but 256 UTF-16 units, so they fit the 128-character limit.
        var options = new S3UploadOptions();
        options.Tags[string.Concat(Enumerable.Repeat("😀", 128))] = "v";
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), options);
    }

    [Fact]
    public async Task UploadAsync_NoOptions_SendsNoOptionalHeaders()
    {
        PutObjectRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream());

        Assert.Null(sent!.Headers.CacheControl);
        Assert.Null(sent.Headers.ContentDisposition);
        Assert.Empty(sent.Metadata.Keys);
        Assert.Empty(sent.TagSet ?? []);
    }

    [Fact]
    public async Task UploadAsync_PreconditionFailed_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("At least one of the pre-conditions you specified did not hold")
            {
                StatusCode = HttpStatusCode.PreconditionFailed,
                ErrorCode = "PreconditionFailed",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.UploadAsync(
            _faker.BucketName(), _faker.Key(), new MemoryStream(), new S3UploadOptions { Overwrite = false }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("PreconditionFailed", error.ErrorCode);
        Assert.IsType<AmazonS3Exception>(error.InnerException);
    }

    [Fact]
    public async Task UploadAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("", "key")]
    [InlineData(" ", "key")]
    [InlineData("bucket", "")]
    [InlineData("bucket", " ")]
    public async Task UploadAsync_BlankBucketOrKey_ThrowsArgumentException(string bucket, string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.UploadAsync(bucket, key, new MemoryStream()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_KeyOver1024Bytes_ThrowsArgumentException()
    {
        // 342 three-byte characters make 1,026 bytes in UTF-8, though the string is only 342 characters long.
        var key = new string('€', 342);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), key, new MemoryStream()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_UnreadableContent_ThrowsArgumentException()
    {
        var closed = new MemoryStream();
        closed.Dispose();

        await Assert.ThrowsAsync<ArgumentException>(() => _client.UploadAsync(_faker.BucketName(), _faker.Key(), closed));
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.UploadAsync(_faker.BucketName(), _faker.Key(), null!));
        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_ContentOverTenThousandPartsOf5Gibibytes_ThrowsArgumentException()
    {
        var content = new Mock<Stream>();
        content.SetupGet(s => s.CanRead).Returns(true);
        content.SetupGet(s => s.CanSeek).Returns(true);
        content.SetupGet(s => s.Length).Returns(10_000L * 5 * 1024 * 1024 * 1024 + 1);
        content.SetupGet(s => s.Position).Returns(0);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), content.Object));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(-1L, 8L * 1024 * 1024, 4)]
    [InlineData(5L * 1024 * 1024 * 1024 + 1, 8L * 1024 * 1024, 4)]
    [InlineData(16L * 1024 * 1024, 5L * 1024 * 1024 - 1, 4)]
    [InlineData(16L * 1024 * 1024, 5L * 1024 * 1024 * 1024 + 1, 4)]
    [InlineData(16L * 1024 * 1024, 8L * 1024 * 1024, 0)]
    public async Task UploadAsync_InvalidTransferOptions_ThrowsArgumentException(long threshold, long partSize,
        int concurrency)
    {
        var options = new S3UploadOptions();
        options.Transfer.MultipartThreshold = threshold;
        options.Transfer.PartSize = partSize;
        options.Transfer.MaximumConcurrency = concurrency;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), options));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_ContentBelowThreshold_SendsOnePutObject()
    {
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new PutObjectResponse { ETag = "\"one\"" });
        var options = new S3UploadOptions();
        options.Transfer.MultipartThreshold = 100;

        var result = await _client.UploadAsync(_faker.BucketName(), _faker.Key(),
            new MemoryStream(_faker.Random.Bytes(99)), options);

        Assert.Equal("\"one\"", result.ETag);
    }

    [Fact]
    public async Task UploadAsync_KeyOf1024MultiByteBytes_IsAccepted()
    {
        // "é" is 2 bytes in UTF-8, so 512 of them are exactly the 1,024-byte limit.
        var key = new string('é', 512);
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), key, new MemoryStream());
    }

    [Fact]
    public async Task UploadAsync_KeyOver1024MultiByteBytes_ThrowsArgumentException()
    {
        var key = new string('é', 513);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.UploadAsync(_faker.BucketName(), key, new MemoryStream()));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_NullContent_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _client.UploadAsync(_faker.BucketName(), _faker.Key(), null!));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadAsync_ExactlyTenTags_IsAccepted()
    {
        var options = new S3UploadOptions();
        for (var i = 0; i < 10; i++)
            options.Tags[$"tag{i}"] = _faker.Random.Word();
        PutObjectRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None))
            .Callback<PutObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectResponse());

        await _client.UploadAsync(_faker.BucketName(), _faker.Key(), new MemoryStream(), options);

        Assert.Equal(10, sent!.TagSet.Count);
    }
}
