using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientCopiesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(5005);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientCopiesTests() => _client = new S3StorageClient(_sdk.Object);

    private void SetupSource(long size = 1024, string etag = "\"src\"") =>
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ContentLength = size, ETag = etag });

    [Fact]
    public async Task CopyAsync_NoOptions_CopiesSourceMetadataAndTags()
    {
        var (sourceBucket, sourceKey) = (_faker.BucketName(), _faker.Key());
        var (destinationBucket, destinationKey) = (_faker.BucketName(), _faker.Key());
        SetupSource();
        CopyObjectRequest? sent = null;
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .Callback<CopyObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CopyObjectResponse { ETag = "\"new\"", VersionId = "v2", SourceVersionId = "v1" });

        var result = await _client.CopyAsync(sourceBucket, sourceKey, destinationBucket, destinationKey);

        Assert.Equal(new S3CopyResult("\"new\"", "v2", "v1"), result);
        Assert.Equal((sourceBucket, sourceKey), (sent!.SourceBucket, sent.SourceKey));
        Assert.Equal((destinationBucket, destinationKey), (sent.DestinationBucket, sent.DestinationKey));
        Assert.NotEqual(S3MetadataDirective.REPLACE, sent.MetadataDirective);
        Assert.NotEqual(TaggingDirective.REPLACE, sent.TaggingDirective);
        Assert.Null(sent.IfNoneMatch);
    }

    [Fact]
    public async Task CopyAsync_MetadataAndTagsGiven_ReplacesThem()
    {
        SetupSource();
        CopyObjectRequest? sent = null;
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .Callback<CopyObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CopyObjectResponse());
        var options = new S3CopyOptions
        {
            ContentType = "text/csv",
            Overwrite = false,
            SourceVersionId = "v7",
            SourceIfMatch = "\"src\"",
            StorageClass = S3StorageClass.GlacierInstantRetrieval,
        };
        options.Metadata["owner"] = "billing";
        options.Tags["team"] = "finance";

        await _client.CopyAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key(), options);

        Assert.Equal(S3MetadataDirective.REPLACE, sent!.MetadataDirective);
        Assert.Equal("text/csv", sent.ContentType);
        Assert.Equal("billing", sent.Metadata["owner"]);
        Assert.Equal(TaggingDirective.REPLACE, sent.TaggingDirective);
        Assert.Equal("finance", Assert.Single(sent.TagSet).Value);
        Assert.Equal("*", sent.IfNoneMatch);
        Assert.Equal("v7", sent.SourceVersionId);
        Assert.Equal("\"src\"", sent.ETagToMatch);
        Assert.Equal(S3StorageClass.GlacierInstantRetrieval, sent.StorageClass);
    }

    [Fact]
    public async Task MoveAsync_SourceExists_CopiesThenDeletesSameContent()
    {
        var (sourceBucket, sourceKey) = (_faker.BucketName(), _faker.Key());
        var calls = new List<string>();
        CopyObjectRequest? copy = null;
        DeleteObjectRequest? delete = null;
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .Callback(() => calls.Add("head"))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"src\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .Callback<CopyObjectRequest, CancellationToken>((request, _) => { calls.Add("copy"); copy = request; })
            .ReturnsAsync(new CopyObjectResponse());
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .Callback<DeleteObjectRequest, CancellationToken>((request, _) => { calls.Add("delete"); delete = request; })
            .ReturnsAsync(new DeleteObjectResponse());

        await _client.MoveAsync(sourceBucket, sourceKey, _faker.BucketName(), _faker.Key());

        Assert.Equal(["head", "copy", "delete"], calls);
        Assert.Equal("\"src\"", copy!.ETagToMatch);
        Assert.Equal((sourceBucket, sourceKey, "\"src\""), (delete!.BucketName, delete.Key, delete.IfMatch));
    }

    [Fact]
    public async Task MoveAsync_CopyFails_KeepsSource()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"src\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Precondition Failed")
            {
                StatusCode = HttpStatusCode.PreconditionFailed,
            });

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.MoveAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key()));

        _sdk.Verify(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SetMetadataAsync_ObjectExists_CopiesOntoItselfKeepingHeaders()
    {
        var (bucket, key) = (_faker.BucketName(), _faker.Key());
        var current = new GetObjectMetadataResponse
        {
            ETag = "\"cur\"",
            StorageClass = S3StorageClass.StandardInfrequentAccess,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AWSKMS,
            ServerSideEncryptionKeyManagementServiceKeyId = "synthetic-key",
        };
        current.Headers.ContentType = "application/pdf";
        current.Headers.CacheControl = "max-age=60";
        current.Headers.ContentDisposition = "inline";
        CopyObjectRequest? sent = null;
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(current);
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .Callback<CopyObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new CopyObjectResponse());

        await _client.SetMetadataAsync(bucket, key, new Dictionary<string, string> { ["owner"] = "legal" });

        Assert.Equal((bucket, key, bucket, key),
            (sent!.SourceBucket, sent.SourceKey, sent.DestinationBucket, sent.DestinationKey));
        Assert.Equal(S3MetadataDirective.REPLACE, sent.MetadataDirective);
        Assert.Equal("\"cur\"", sent.ETagToMatch);
        Assert.Equal("legal", sent.Metadata["owner"]);
        Assert.Equal("application/pdf", sent.ContentType);
        Assert.Equal("max-age=60", sent.CacheControl);
        Assert.Equal("inline", sent.ContentDisposition);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, sent.StorageClass);
        Assert.Equal(ServerSideEncryptionMethod.AWSKMS, sent.ServerSideEncryptionMethod);
        Assert.Equal("synthetic-key", sent.ServerSideEncryptionKeyManagementServiceKeyId);
    }

    [Fact]
    public async Task CopyAsync_InvalidArguments_ThrowsBeforeCallingAws()
    {
        var options = new S3CopyOptions();
        for (var i = 0; i < 11; i++)
            options.Tags[$"tag{i}"] = "v";

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.CopyAsync("", _faker.Key(), _faker.BucketName(), _faker.Key()));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.CopyAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), new string('k', 1025)));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.CopyAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key(), options));
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _client.SetMetadataAsync(_faker.BucketName(), _faker.Key(), null!));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MoveAsync_SourceVersionId_DeletesThatVersionWithoutCondition()
    {
        DeleteObjectRequest? delete = null;
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"src\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new CopyObjectResponse());
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .Callback<DeleteObjectRequest, CancellationToken>((request, _) => delete = request)
            .ReturnsAsync(new DeleteObjectResponse());

        await _client.MoveAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key(),
            new S3CopyOptions { SourceVersionId = "v3" });

        Assert.Equal("v3", delete!.VersionId);
        Assert.Null(delete.IfMatch);
    }

    [Fact]
    public async Task MoveAsync_DeleteFails_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"src\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new CopyObjectResponse());
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Access Denied")
            {
                StatusCode = HttpStatusCode.Forbidden,
                ErrorCode = "AccessDenied",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.MoveAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key()));

        Assert.Equal("AccessDenied", error.ErrorCode);
    }

    [Fact]
    public async Task MoveAsync_SourceMissing_ThrowsWithoutCopying()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Not Found") { StatusCode = HttpStatusCode.NotFound });

        await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.MoveAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key()));

        _sdk.Verify(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SetMetadataAsync_ObjectChangedMeanwhile_ThrowsPreconditionFailed()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"old\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Precondition Failed")
            {
                StatusCode = HttpStatusCode.PreconditionFailed,
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() => _client.SetMetadataAsync(_faker.BucketName(),
            _faker.Key(), new Dictionary<string, string> { ["owner"] = "legal" }));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
    }

    [Fact]
    public async Task CopyAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.CopyAsync(_faker.BucketName(),
            _faker.Key(), _faker.BucketName(), _faker.Key(), null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MoveAsync_DestinationIsSource_ThrowsArgumentExceptionBeforeCallingAws()
    {
        var (bucket, key) = (_faker.BucketName(), _faker.Key());

        await Assert.ThrowsAsync<ArgumentException>(() => _client.MoveAsync(bucket, key, bucket, key));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task MoveAsync_KeyDiffersOnlyInCase_IsAMove()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ETag = "\"src\"" });
        _sdk.Setup(s => s.CopyObjectAsync(It.IsAny<CopyObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new CopyObjectResponse());
        _sdk.Setup(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), CancellationToken.None))
            .ReturnsAsync(new DeleteObjectResponse());
        var bucket = _faker.BucketName();

        await _client.MoveAsync(bucket, "reports/q1.csv", bucket, "reports/Q1.csv");

        _sdk.Verify(s => s.DeleteObjectAsync(It.IsAny<DeleteObjectRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CopyAsync_SourceOver5Gibibytes_CopiesInPartsTiedToTheSourceETag()
    {
        const long size = 6L * 1024 * 1024 * 1024;
        var (bucket, key) = (_faker.BucketName(), _faker.Key());
        var source = new GetObjectMetadataResponse { ContentLength = size, ETag = "\"big\"" };
        source.Headers.ContentType = "video/mp4";
        source.Metadata.Add("camera", "front");
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(source);
        InitiateMultipartUploadRequest? started = null;
        _sdk.Setup(s => s.InitiateMultipartUploadAsync(It.IsAny<InitiateMultipartUploadRequest>(),
                CancellationToken.None))
            .Callback<InitiateMultipartUploadRequest, CancellationToken>((request, _) => started = request)
            .ReturnsAsync(new InitiateMultipartUploadResponse { UploadId = "u1" });
        var parts = new System.Collections.Concurrent.ConcurrentBag<CopyPartRequest>();
        _sdk.Setup(s => s.CopyPartAsync(It.IsAny<CopyPartRequest>(), It.IsAny<CancellationToken>()))
            .Callback<CopyPartRequest, CancellationToken>((request, _) => parts.Add(request))
            .ReturnsAsync((CopyPartRequest request, CancellationToken _) =>
                new CopyPartResponse { ETag = $"\"p{request.PartNumber}\"" });
        CompleteMultipartUploadRequest? completed = null;
        _sdk.Setup(s => s.CompleteMultipartUploadAsync(It.IsAny<CompleteMultipartUploadRequest>(),
                CancellationToken.None))
            .Callback<CompleteMultipartUploadRequest, CancellationToken>((request, _) => completed = request)
            .ReturnsAsync(new CompleteMultipartUploadResponse { ETag = "\"copy-12\"" });

        var result = await _client.CopyAsync(bucket, key, _faker.BucketName(), _faker.Key());

        // 6 GiB in the default 512 MiB parts is 12 parts covering every byte once.
        var ordered = parts.OrderBy(part => part.PartNumber).ToList();
        Assert.Equal(12, ordered.Count);
        Assert.Equal(0, ordered[0].FirstByte);
        Assert.Equal(size - 1, ordered[^1].LastByte);
        Assert.All(ordered.Zip(ordered.Skip(1)), pair => Assert.Equal(pair.First.LastByte + 1, pair.Second.FirstByte));
        Assert.All(ordered, part => Assert.Equal("\"big\"", Assert.Single(part.ETagToMatch)));
        Assert.Equal("video/mp4", started!.ContentType);
        Assert.Equal("front", started.Metadata["camera"]);
        Assert.Equal(Enumerable.Range(1, 12), completed!.PartETags.Select(part => part.PartNumber ?? 0));
        Assert.Equal("\"copy-12\"", result.ETag);
    }

    [Fact]
    public async Task CopyAsync_PartFailsDuringCopyInParts_AbortsTheUpload()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse { ContentLength = 6L * 1024 * 1024 * 1024, ETag = "\"big\"" });
        _sdk.Setup(s => s.InitiateMultipartUploadAsync(It.IsAny<InitiateMultipartUploadRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new InitiateMultipartUploadResponse { UploadId = "u1" });
        _sdk.Setup(s => s.CopyPartAsync(It.IsAny<CopyPartRequest>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new AmazonS3Exception("changed")
            {
                StatusCode = HttpStatusCode.PreconditionFailed,
                ErrorCode = "PreconditionFailed",
            });
        AbortMultipartUploadRequest? aborted = null;
        _sdk.Setup(s => s.AbortMultipartUploadAsync(It.IsAny<AbortMultipartUploadRequest>(), CancellationToken.None))
            .Callback<AbortMultipartUploadRequest, CancellationToken>((request, _) => aborted = request)
            .ReturnsAsync(new AbortMultipartUploadResponse());

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.CopyAsync(_faker.BucketName(), _faker.Key(), _faker.BucketName(), _faker.Key()));

        Assert.Equal(HttpStatusCode.PreconditionFailed, error.StatusCode);
        Assert.Equal("u1", aborted!.UploadId);
    }

    [Fact]
    public async Task SetMetadataAsync_ObjectOver5Gibibytes_CopiesItOntoItselfInPartsWithTheNewMetadata()
    {
        var (bucket, key) = (_faker.BucketName(), _faker.Key());
        var current = new GetObjectMetadataResponse
        {
            ContentLength = 6L * 1024 * 1024 * 1024,
            ETag = "\"big\"",
            StorageClass = S3StorageClass.StandardInfrequentAccess,
        };
        current.Headers.ContentType = "video/mp4";
        current.Metadata.Add("old", "value");
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(current);
        InitiateMultipartUploadRequest? started = null;
        _sdk.Setup(s => s.InitiateMultipartUploadAsync(It.IsAny<InitiateMultipartUploadRequest>(),
                CancellationToken.None))
            .Callback<InitiateMultipartUploadRequest, CancellationToken>((request, _) => started = request)
            .ReturnsAsync(new InitiateMultipartUploadResponse { UploadId = "u1" });
        _sdk.Setup(s => s.CopyPartAsync(It.IsAny<CopyPartRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CopyPartResponse { ETag = "\"p\"" });
        _sdk.Setup(s => s.CompleteMultipartUploadAsync(It.IsAny<CompleteMultipartUploadRequest>(),
                CancellationToken.None))
            .ReturnsAsync(new CompleteMultipartUploadResponse { ETag = "\"new\"" });

        await _client.SetMetadataAsync(bucket, key, new Dictionary<string, string> { ["stage"] = "final" });

        Assert.Equal((bucket, key), (started!.BucketName, started.Key));
        Assert.Equal("video/mp4", started.ContentType);
        Assert.Equal(S3StorageClass.StandardInfrequentAccess, started.StorageClass);
        Assert.Equal("final", started.Metadata["stage"]);
        Assert.DoesNotContain("x-amz-meta-old", started.Metadata.Keys);
    }
}
