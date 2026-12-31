using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientListingTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3004);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientListingTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task GetObjectsAsync_SeveralPages_ReadsEveryPage()
    {
        var bucket = _faker.BucketName();
        var first = Objects(3);
        var second = Objects(2);
        var sent = new List<(string? Prefix, string? Token)>();
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), CancellationToken.None))
            .Callback<ListObjectsV2Request, CancellationToken>((request, _) =>
                sent.Add((request.Prefix, request.ContinuationToken)))
            .ReturnsAsync(() => sent.Count == 1
                ? new ListObjectsV2Response { S3Objects = first, IsTruncated = true, NextContinuationToken = "page-2" }
                : new ListObjectsV2Response { S3Objects = second, IsTruncated = false });

        var keys = new List<string>();
        await foreach (var item in _client.GetObjectsAsync(bucket, "reports/"))
            keys.Add(item.Key);

        Assert.Equal(first.Concat(second).Select(o => o.Key), keys);
        Assert.Equal([("reports/", null), ("reports/", "page-2")], sent);
    }

    [Fact]
    public async Task GetObjectsAsync_Object_ReturnsItsDetails()
    {
        var item = new S3Object
        {
            Key = "a.txt",
            Size = 1234,
            ETag = "\"e\"",
            LastModified = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        };
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), CancellationToken.None))
            .ReturnsAsync(new ListObjectsV2Response { S3Objects = [item], IsTruncated = false });

        var details = await Single(_client.GetObjectsAsync(_faker.BucketName()));

        Assert.Equal(new S3ObjectDetails("a.txt", 1234, new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero), "\"e\""),
            details);
    }

    [Fact]
    public async Task GetObjectsAsync_EmptyBucket_ReturnsNothing()
    {
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), CancellationToken.None))
            .ReturnsAsync(new ListObjectsV2Response { S3Objects = null, IsTruncated = false });

        await foreach (var _ in _client.GetObjectsAsync(_faker.BucketName()))
            Assert.Fail("An empty bucket has no objects.");
    }

    [Fact]
    public async Task GetObjectsAsync_CancelledBetweenPages_Stops()
    {
        using var cancellation = new CancellationTokenSource();
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), cancellation.Token))
            .ReturnsAsync(new ListObjectsV2Response { S3Objects = Objects(1), IsTruncated = true, NextContinuationToken = "next" });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in _client.GetObjectsAsync(_faker.BucketName(), cancellationToken: cancellation.Token))
                await cancellation.CancelAsync();
        });

        _sdk.Verify(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetObjectsAsync_AwsError_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Access Denied")
            {
                StatusCode = HttpStatusCode.Forbidden,
                ErrorCode = "AccessDenied",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => Single(_client.GetObjectsAsync(_faker.BucketName())));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public void GetObjectsAsync_BlankBucket_ThrowsWhenCalled()
    {
        Assert.Throws<ArgumentException>(() => _client.GetObjectsAsync(" "));

        _sdk.VerifyNoOtherCalls();
    }

    private List<S3Object> Objects(int count) =>
        Enumerable.Range(0, count)
            .Select(_ => new S3Object { Key = _faker.Key(), Size = _faker.Random.Long(0, 10_000) })
            .ToList();

    private static async Task<S3ObjectDetails> Single(IAsyncEnumerable<S3ObjectDetails> items)
    {
        var all = new List<S3ObjectDetails>();
        await foreach (var item in items)
            all.Add(item);
        return Assert.Single(all);
    }
}
