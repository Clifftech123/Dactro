using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientDownloadsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3002);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientDownloadsTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task DownloadAsync_ObjectExists_ReturnsContentAndDetails()
    {
        var bucket = _faker.BucketName();
        var key = _faker.Key();
        var bytes = _faker.Random.Bytes(48);
        var modified = new DateTime(2026, 12, 31, 10, 30, 0, DateTimeKind.Utc);
        var response = new GetObjectResponse
        {
            ResponseStream = new MemoryStream(bytes),
            ContentLength = bytes.Length,
            ETag = "\"abc\"",
            LastModified = modified,
            VersionId = "v2",
        };
        response.Headers.ContentType = "application/pdf";
        response.Metadata.Add("x-amz-meta-owner", "billing");
        response.StorageClass = S3StorageClass.Glacier;
        GetObjectRequest? sent = null;
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .Callback<GetObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(response);

        await using var download = await _client.DownloadAsync(bucket, key);

        using var copy = new MemoryStream();
        await download.Content.CopyToAsync(copy);
        Assert.Equal(bytes, copy.ToArray());
        Assert.Equal("application/pdf", download.ContentType);
        Assert.Equal(48, download.ContentLength);
        Assert.Equal("\"abc\"", download.ETag);
        Assert.Equal("v2", download.VersionId);
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 10, 30, 0, TimeSpan.Zero), download.LastModified);
        Assert.Equal("billing", download.Metadata["owner"]);
        Assert.Equal(S3StorageClass.Glacier, download.StorageClass);
        Assert.Equal(bucket, sent!.BucketName);
        Assert.Null(sent.ByteRange);
        Assert.Equal(key, sent.Key);
    }

    [Fact]
    public async Task DownloadAsync_RangeVersionAndConditions_SendsThemToAws()
    {
        GetObjectRequest? sent = null;
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .Callback<GetObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetObjectResponse { ResponseStream = new MemoryStream(), ContentRange = "bytes 0-99/2048" });
        var since = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.FromHours(2));

        await using var download = await _client.DownloadAsync(_faker.BucketName(), _faker.Key(), new S3DownloadOptions
        {
            Range = new S3ByteRange(0, 99),
            VersionId = "v3",
            IfMatch = "\"a\"",
            IfNoneMatch = "\"b\"",
            IfModifiedSince = since,
            IfUnmodifiedSince = since.AddDays(1),
        });

        Assert.Equal("bytes 0-99/2048", download.ContentRange);
        Assert.Equal(0, sent!.ByteRange.Start);
        Assert.Equal(99, sent.ByteRange.End);
        Assert.Equal("v3", sent.VersionId);
        Assert.Equal("\"a\"", sent.EtagToMatch);
        Assert.Equal("\"b\"", sent.EtagToNotMatch);
        Assert.Equal(new DateTime(2026, 6, 1, 10, 0, 0, DateTimeKind.Utc), sent.ModifiedSinceDate);
        Assert.Equal(new DateTime(2026, 6, 2, 10, 0, 0, DateTimeKind.Utc), sent.UnmodifiedSinceDate);
    }

    [Theory]
    [InlineData(-1, 10)]
    [InlineData(10, 9)]
    public async Task DownloadAsync_InvalidRange_ThrowsArgumentException(long start, long end)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.DownloadAsync(_faker.BucketName(), _faker.Key(),
            new S3DownloadOptions { Range = new S3ByteRange(start, end) }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DownloadAsync_IfNoneMatchMatches_ThrowsNotModified()
    {
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Not Modified") { StatusCode = HttpStatusCode.NotModified });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.DownloadAsync(_faker.BucketName(),
            _faker.Key(), new S3DownloadOptions { IfNoneMatch = "\"a\"" }));

        Assert.Equal(HttpStatusCode.NotModified, error.StatusCode);
    }

    [Fact]
    public async Task DisposeAsync_Download_ClosesContent()
    {
        var content = new MemoryStream(_faker.Random.Bytes(8));
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectResponse { ResponseStream = content });

        var download = await _client.DownloadAsync(_faker.BucketName(), _faker.Key());
        download.Dispose();

        Assert.False(content.CanRead);
    }

    [Fact]
    public async Task DownloadAsync_ObjectMissing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("The specified key does not exist.")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchKey",
                RequestId = "synthetic-request",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DownloadAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
        Assert.Equal("NoSuchKey", error.ErrorCode);
        Assert.Equal("synthetic-request", error.RequestId);
    }

    [Fact]
    public async Task DownloadAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DownloadAsync(_faker.BucketName(), _faker.Key(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("", "key")]
    [InlineData("bucket", " ")]
    public async Task DownloadAsync_BlankBucketOrKey_ThrowsArgumentException(string bucket, string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.DownloadAsync(bucket, key));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DownloadAsync_LastModifiedWithoutKind_IsReadAsUtc()
    {
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectResponse
            {
                ResponseStream = new MemoryStream(),
                LastModified = new DateTime(2026, 5, 6, 7, 8, 9, DateTimeKind.Unspecified),
            });

        await using var download = await _client.DownloadAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal(new DateTimeOffset(2026, 5, 6, 7, 8, 9, TimeSpan.Zero), download.LastModified);
    }

    [Fact]
    public async Task DownloadAsync_NoOptions_SendsNoConditions()
    {
        GetObjectRequest? sent = null;
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .Callback<GetObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetObjectResponse { ResponseStream = new MemoryStream() });

        await using var download = await _client.DownloadAsync(_faker.BucketName(), _faker.Key());

        Assert.Null(sent!.VersionId);
        Assert.Null(sent.EtagToMatch);
        Assert.Null(sent.EtagToNotMatch);
        Assert.Null(sent.ByteRange);
    }

    [Fact]
    public async Task DownloadAsync_IfMatchFails_ThrowsPreconditionFailed()
    {
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Precondition Failed")
            {
                StatusCode = HttpStatusCode.PreconditionFailed,
                ErrorCode = "PreconditionFailed",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.DownloadAsync(_faker.BucketName(),
            _faker.Key(), new S3DownloadOptions { IfMatch = "\"old\"" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("PreconditionFailed", error.ErrorCode);
    }

    [Fact]
    public async Task DownloadAsync_ArchivedObject_ThrowsInvalidObjectState()
    {
        _sdk.Setup(s => s.GetObjectAsync(It.IsAny<GetObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("The operation is not valid for the object's storage class")
            {
                StatusCode = HttpStatusCode.Forbidden,
                ErrorCode = "InvalidObjectState",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DownloadAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal("InvalidObjectState", error.ErrorCode);
    }
}
