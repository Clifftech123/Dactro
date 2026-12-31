using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientDeletesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3003);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientDeletesTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task DeleteAsync_ObjectExists_DeletesIt()
    {
        var bucket = _faker.BucketName();
        var key = _faker.Key();
        DeleteObjectRequest? sent = null;
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .Callback<DeleteObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new DeleteObjectResponse());

        await _client.DeleteAsync(bucket, key);

        Assert.Equal(bucket, sent!.BucketName);
        Assert.Equal(key, sent.Key);
        Assert.Null(sent.VersionId);
        Assert.Null(sent.IfMatch);
    }

    [Fact]
    public async Task DeleteAsync_VersionAndIfMatch_SendsThemToAws()
    {
        DeleteObjectRequest? sent = null;
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .Callback<DeleteObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new DeleteObjectResponse());

        await _client.DeleteAsync(_faker.BucketName(), _faker.Key(),
            new S3DeleteOptions { VersionId = "v9", IfMatch = "\"e\"" });

        Assert.Equal("v9", sent!.VersionId);
        Assert.Equal("\"e\"", sent.IfMatch);
    }

    [Fact]
    public async Task DeleteAsync_ObjectMissing_DoesNothing()
    {
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("The specified key does not exist.")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchKey",
            });

        await _client.DeleteAsync(_faker.BucketName(), _faker.Key());
    }

    [Fact]
    public async Task DeleteAsync_BucketMissing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("The specified bucket does not exist")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchBucket",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Access Denied")
            {
                StatusCode = HttpStatusCode.Forbidden,
                ErrorCode = "AccessDenied",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DeleteAsync(_faker.BucketName(), _faker.Key(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(" ", "key")]
    [InlineData("bucket", "")]
    public async Task DeleteAsync_BlankBucketOrKey_ThrowsArgumentException(string bucket, string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.DeleteAsync(bucket, key));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteManyAsync_MoreThan1000Keys_SendsBatchesOf1000()
    {
        var keys = Enumerable.Range(0, 2500).Select(i => $"file-{i}.txt").ToList();
        var batches = new List<int>();
        _sdk.Setup(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), CancellationToken.None))
            .ReturnsAsync((DeleteObjectsRequest request, CancellationToken _) =>
            {
                batches.Add(request.Objects.Count);
                return new DeleteObjectsResponse
                {
                    DeletedObjects = request.Objects.Select(o => new DeletedObject { Key = o.Key }).ToList(),
                };
            });

        var result = await _client.DeleteManyAsync(_faker.BucketName(), keys);

        Assert.Equal([1000, 1000, 500], batches);
        Assert.Equal(keys, result.Deleted);
        Assert.Empty(result.Failed);
    }

    [Fact]
    public async Task DeleteManyAsync_SomeKeysFail_ReportsEachFailure()
    {
        var response = new DeleteObjectsResponse
        {
            DeletedObjects = [new DeletedObject { Key = "a.txt" }],
            DeleteErrors = [new DeleteError { Key = "b.txt", Code = "AccessDenied", Message = "Access Denied" }],
        };
        _sdk.Setup(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), CancellationToken.None))
            .ThrowsAsync(new DeleteObjectsException(response));

        var result = await _client.DeleteManyAsync(_faker.BucketName(), ["a.txt", "b.txt"]);

        Assert.Equal(["a.txt"], result.Deleted);
        Assert.Equal(new S3DeleteFailure("b.txt", "AccessDenied", "Access Denied"), Assert.Single(result.Failed));
    }

    [Fact]
    public async Task DeleteManyAsync_RequestFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("No Such Bucket")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchBucket",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.DeleteManyAsync(_faker.BucketName(), ["a.txt"]));

        Assert.Equal("NoSuchBucket", error.ErrorCode);
    }

    [Fact]
    public async Task DeleteManyAsync_NoKeys_SendsNothing()
    {
        var result = await _client.DeleteManyAsync(_faker.BucketName(), []);

        Assert.Empty(result.Deleted);
        Assert.Empty(result.Failed);
        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteManyAsync_InvalidKey_ThrowsBeforeDeletingAnything()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.DeleteManyAsync(_faker.BucketName(), ["a.txt", ""]));
        await Assert.ThrowsAsync<ArgumentNullException>(() => _client.DeleteManyAsync(_faker.BucketName(), null!));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DeleteManyAsync_CancelledBetweenBatches_StopsSending()
    {
        using var cancellation = new CancellationTokenSource();
        var keys = Enumerable.Range(0, 1500).Select(i => $"file-{i}.txt").ToList();
        _sdk.Setup(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), cancellation.Token))
            .Callback(() => cancellation.Cancel())
            .ReturnsAsync(new DeleteObjectsResponse());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.DeleteManyAsync(_faker.BucketName(), keys, cancellation.Token));

        _sdk.Verify(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task DeleteManyAsync_Exactly1000Keys_SendsOneRequest()
    {
        var keys = Enumerable.Range(0, 1000).Select(i => $"file-{i}.txt").ToList();
        _sdk.Setup(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), CancellationToken.None))
            .ReturnsAsync(new DeleteObjectsResponse());

        await _client.DeleteManyAsync(_faker.BucketName(), keys);

        _sdk.Verify(s => s.DeleteObjectsAsync(It.IsAny<DeleteObjectsRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
