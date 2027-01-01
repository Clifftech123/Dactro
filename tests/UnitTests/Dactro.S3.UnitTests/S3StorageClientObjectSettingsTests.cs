using System.Net;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientObjectSettingsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(2222);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientObjectSettingsTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task GetObjectVersionsAsync_TwoPages_MapsVersionsAndDeleteMarkers()
    {
        var markers = new List<(string?, string?)>();
        _sdk.Setup(s => s.ListVersionsAsync(It.IsAny<ListVersionsRequest>(), It.IsAny<CancellationToken>()))
            .Callback<ListVersionsRequest, CancellationToken>((request, _) =>
                markers.Add((request.KeyMarker, request.VersionIdMarker)))
            .ReturnsAsync(() => markers.Count == 1
                ? new ListVersionsResponse
                {
                    Versions =
                    [
                        new S3ObjectVersion
                        {
                            Key = "a", VersionId = "v2", IsLatest = true, IsDeleteMarker = true, Size = 0,
                        },
                    ],
                    IsTruncated = true,
                    NextKeyMarker = "a",
                    NextVersionIdMarker = "v2",
                }
                : new ListVersionsResponse
                {
                    Versions =
                    [
                        new S3ObjectVersion
                        {
                            Key = "a", VersionId = "v1", IsLatest = false, Size = 7, ETag = "\"e\"",
                            StorageClass = S3StorageClass.Standard,
                        },
                    ],
                    IsTruncated = false,
                });

        var versions = await _client.GetObjectVersionsAsync(_faker.BucketName()).ToListAsync();

        Assert.Equal([(null, null), ("a", "v2")], markers);
        Assert.Equal(new S3ObjectVersionDetails("a", "v2", true, true, null), versions[0]);
        Assert.Equal(new S3ObjectVersionDetails("a", "v1", false, false, null)
        {
            Size = 7,
            ETag = "\"e\"",
            StorageClass = S3StorageClass.Standard,
        }, versions[1]);
    }

    [Fact]
    public async Task SetTagsAsync_Tags_SendsThemForTheVersion()
    {
        PutObjectTaggingRequest? sent = null;
        _sdk.Setup(s => s.PutObjectTaggingAsync(It.IsAny<PutObjectTaggingRequest>(), CancellationToken.None))
            .Callback<PutObjectTaggingRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectTaggingResponse());

        await _client.SetTagsAsync(_faker.BucketName(), _faker.Key(),
            new Dictionary<string, string> { ["team"] = "finance" }, "v3");

        Assert.Equal("v3", sent!.VersionId);
        Assert.Equal(("team", "finance"), (Assert.Single(sent.Tagging.TagSet).Key, sent.Tagging.TagSet[0].Value));
    }

    [Fact]
    public async Task SetTagsAsync_ElevenTags_ThrowsArgumentException()
    {
        var tags = Enumerable.Range(0, 11).ToDictionary(i => $"k{i}", _ => "v");

        await Assert.ThrowsAsync<ArgumentException>(() => _client.SetTagsAsync(_faker.BucketName(), _faker.Key(), tags));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetTagsAsync_Tags_ReturnsThemByKey()
    {
        _sdk.Setup(s => s.GetObjectTaggingAsync(It.IsAny<GetObjectTaggingRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectTaggingResponse { Tagging = [new Tag { Key = "a", Value = "1" }] });

        var tags = await _client.GetTagsAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal(new Dictionary<string, string> { ["a"] = "1" }, tags);
    }

    [Fact]
    public async Task SetAccessControlListAsync_CannedAcl_SendsIt()
    {
        PutObjectAclRequest? sent = null;
        _sdk.Setup(s => s.PutObjectAclAsync(It.IsAny<PutObjectAclRequest>(), CancellationToken.None))
            .Callback<PutObjectAclRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectAclResponse());

        await _client.SetAccessControlListAsync(_faker.BucketName(), _faker.Key(), S3CannedACL.BucketOwnerRead);

        Assert.Equal(S3CannedACL.BucketOwnerRead, sent!.ACL);
        Assert.Null(sent.AccessControlPolicy);
    }

    [Fact]
    public async Task GetLegalHoldAsync_NeverSet_ReturnsFalse()
    {
        _sdk.Setup(s => s.GetObjectLegalHoldAsync(It.IsAny<GetObjectLegalHoldRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchObjectLockConfiguration",
            });

        Assert.False(await _client.GetLegalHoldAsync(_faker.BucketName(), _faker.Key()));
    }

    [Fact]
    public async Task GetRetentionAsync_NeverSet_ReturnsNull()
    {
        _sdk.Setup(s => s.GetObjectRetentionAsync(It.IsAny<GetObjectRetentionRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("none")
            {
                StatusCode = HttpStatusCode.NotFound,
                ErrorCode = "NoSuchObjectLockConfiguration",
            });

        Assert.Null(await _client.GetRetentionAsync(_faker.BucketName(), _faker.Key()));
    }

    [Fact]
    public async Task GetRetentionAsync_BucketWithoutObjectLock_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetObjectRetentionAsync(It.IsAny<GetObjectRetentionRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("no lock")
            {
                StatusCode = HttpStatusCode.BadRequest,
                ErrorCode = "InvalidRequest",
            });

        await Assert.ThrowsAsync<AwsServiceException>(() => _client.GetRetentionAsync(_faker.BucketName(), _faker.Key()));
    }

    [Fact]
    public async Task SetRetentionAsync_Compliance_SendsModeDateAndNoBypass()
    {
        PutObjectRetentionRequest? sent = null;
        _sdk.Setup(s => s.PutObjectRetentionAsync(It.IsAny<PutObjectRetentionRequest>(), CancellationToken.None))
            .Callback<PutObjectRetentionRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new PutObjectRetentionResponse());
        var until = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.FromHours(2));

        await _client.SetRetentionAsync(_faker.BucketName(), _faker.Key(),
            new S3ObjectRetention(ObjectLockRetentionMode.Compliance, until));

        Assert.Equal(ObjectLockRetentionMode.Compliance, sent!.Retention.Mode);
        Assert.Equal(new DateTime(2029, 12, 31, 22, 0, 0, DateTimeKind.Utc), sent.Retention.RetainUntilDate);
        Assert.Null(sent.BypassGovernanceRetention);
    }

    [Theory]
    [InlineData("ml/faces")]
    [InlineData("has space")]
    [InlineData("aws.reserved")]
    [InlineData("S3.reserved")]
    public async Task SetAnnotationAsync_InvalidName_ThrowsArgumentException(string name)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetAnnotationAsync(_faker.BucketName(), _faker.Key(), name, [1]));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetAnnotationAsync_NameOf513Characters_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetAnnotationAsync(_faker.BucketName(), _faker.Key(), new string('a', 513), [1]));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1024 * 1024 + 1)]
    public async Task SetAnnotationAsync_PayloadOutOfRange_ThrowsArgumentException(int size)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.SetAnnotationAsync(_faker.BucketName(), _faker.Key(), "ml.sentiment", new byte[size]));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SetAnnotationAsync_ValidAnnotation_SendsNameAndPayload()
    {
        PutObjectAnnotationRequest? sent = null;
        byte[]? payload = null;
        _sdk.Setup(s => s.PutObjectAnnotationAsync(It.IsAny<PutObjectAnnotationRequest>(), CancellationToken.None))
            .Callback<PutObjectAnnotationRequest, CancellationToken>((request, _) =>
            {
                sent = request;
                payload = request.AnnotationPayload.ToArray();
            })
            .ReturnsAsync(new PutObjectAnnotationResponse());

        await _client.SetAnnotationAsync(_faker.BucketName(), _faker.Key(), "ml.sentiment",
            Encoding.UTF8.GetBytes("positive"), "v1");

        Assert.Equal(("ml.sentiment", "v1"), (sent!.AnnotationName, sent.VersionId));
        Assert.Equal("positive", Encoding.UTF8.GetString(payload!));
    }

    [Fact]
    public async Task RenameAsync_OverwriteFalse_SendsTheSourceAndIfNoneMatch()
    {
        RenameObjectRequest? sent = null;
        _sdk.Setup(s => s.RenameObjectAsync(It.IsAny<RenameObjectRequest>(), CancellationToken.None))
            .Callback<RenameObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new RenameObjectResponse());

        await _client.RenameAsync("photos--use1-az4--x-s3", "old.jpg", "new.jpg",
            new S3RenameOptions { Overwrite = false, SourceIfMatch = "\"s\"" });

        Assert.Equal(("photos--use1-az4--x-s3", "new.jpg", "old.jpg"), (sent!.BucketName, sent.Key, sent.RenameSource));
        Assert.Equal("*", sent.DestinationIfNoneMatch);
        Assert.Equal("\"s\"", sent.SourceIfMatch);
    }

    [Fact]
    public async Task RenameAsync_OverwriteFalseWithDestinationIfMatch_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.RenameAsync(_faker.BucketName(), "a", "b",
            new S3RenameOptions { Overwrite = false, DestinationIfMatch = "\"d\"" }));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateEncryptionAsync_KmsKey_SendsItWithBucketKey()
    {
        UpdateObjectEncryptionRequest? sent = null;
        _sdk.Setup(s => s.UpdateObjectEncryptionAsync(It.IsAny<UpdateObjectEncryptionRequest>(),
                CancellationToken.None))
            .Callback<UpdateObjectEncryptionRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new UpdateObjectEncryptionResponse());

        await _client.UpdateEncryptionAsync(_faker.BucketName(), _faker.Key(), "arn:aws:kms:eu-west-1:1:key/k",
            bucketKeyEnabled: true);

        Assert.Equal("arn:aws:kms:eu-west-1:1:key/k", sent!.ObjectEncryption.SSEKMS.KMSKeyArn);
        Assert.True(sent.ObjectEncryption.SSEKMS.BucketKeyEnabled);
    }

    [Fact]
    public async Task GetTorrentAsync_Object_ReturnsTheTorrentBytes()
    {
        _sdk.Setup(s => s.GetObjectTorrentAsync(It.IsAny<GetObjectTorrentRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectTorrentResponse { ResponseStream = new MemoryStream([100, 56, 58]) });

        var torrent = await _client.GetTorrentAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal([100, 56, 58], torrent);
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_Options_SignsVersionAndResponseHeaders()
    {
        GetPreSignedUrlRequest? sent = null;
        _sdk.Setup(s => s.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>()))
            .Callback<GetPreSignedUrlRequest>(request => sent = request)
            .ReturnsAsync("https://synthetic.example/get");

        await _client.GenerateDownloadUrlAsync(_faker.BucketName(), _faker.Key(), TimeSpan.FromMinutes(1),
            new S3DownloadUrlOptions { VersionId = "v5", ContentDisposition = "attachment", ContentType = "text/csv" });

        Assert.Equal("v5", sent!.VersionId);
        Assert.Equal("attachment", sent.ResponseHeaderOverrides.ContentDisposition);
        Assert.Equal("text/csv", sent.ResponseHeaderOverrides.ContentType);
    }

    [Fact]
    public async Task GeneratePresignedPostAsync_Options_SignsFieldsAsConditions()
    {
        CreatePresignedPostRequest? sent = null;
        _sdk.Setup(s => s.CreatePresignedPostAsync(It.IsAny<CreatePresignedPostRequest>()))
            .Callback<CreatePresignedPostRequest>(request => sent = request)
            .ReturnsAsync(new CreatePresignedPostResponse
            {
                Url = "https://synthetic.example/bucket",
                Fields = new Dictionary<string, string> { ["key"] = "k", ["Policy"] = "p" },
            });
        var options = new S3PresignedPostOptions { ContentType = "image/png", MaximumSize = 100 };
        options.Metadata["uploader"] = "web";

        var post = await _client.GeneratePresignedPostAsync(_faker.BucketName(), _faker.Key(), TimeSpan.FromMinutes(1),
            options);

        Assert.Equal(new Uri("https://synthetic.example/bucket"), post.Url);
        Assert.Equal("p", post.Fields["Policy"]);
        Assert.Equal("image/png", sent!.Fields["Content-Type"]);
        Assert.Equal("web", sent.Fields["x-amz-meta-uploader"]);
        Assert.Equal(3, sent.Conditions.Count);
    }

    [Theory]
    [InlineData(-1L, null)]
    [InlineData(null, -1L)]
    [InlineData(10L, 5L)]
    public async Task GeneratePresignedPostAsync_InvalidSizes_ThrowsArgumentException(long? minimum, long? maximum)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GeneratePresignedPostAsync(_faker.BucketName(),
            _faker.Key(), TimeSpan.FromMinutes(1),
            new S3PresignedPostOptions { MinimumSize = minimum, MaximumSize = maximum }));

        _sdk.VerifyNoOtherCalls();
    }
}
