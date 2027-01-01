using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientPropertiesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(4004);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientPropertiesTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task GetPropertiesAsync_ObjectExists_ReturnsEveryProperty()
    {
        var bucket = _faker.BucketName();
        var key = _faker.Key();
        var response = new GetObjectMetadataResponse
        {
            ContentLength = 2048,
            ETag = "\"abc\"",
            VersionId = "v2",
            LastModified = new DateTime(2026, 3, 4, 5, 6, 7, DateTimeKind.Utc),
            StorageClass = S3StorageClass.Glacier,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AWSKMS,
            ServerSideEncryptionKeyManagementServiceKeyId = "synthetic-key",
            TagsCount = 3,
            PartsCount = 4,
            RestoreInProgress = true,
        };
        response.Headers.ContentType = "application/pdf";
        response.Headers.CacheControl = "no-cache";
        response.Metadata.Add("x-amz-meta-owner", "billing");
        GetObjectMetadataRequest? sent = null;
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .Callback<GetObjectMetadataRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(response);

        var properties = await _client.GetPropertiesAsync(bucket, key, "v2");

        Assert.Equal((bucket, key, "v2"), (sent!.BucketName, sent.Key, sent.VersionId));
        Assert.Equal(2048, properties.ContentLength);
        Assert.Equal("application/pdf", properties.ContentType);
        Assert.Equal("no-cache", properties.CacheControl);
        Assert.Equal("\"abc\"", properties.ETag);
        Assert.Equal("v2", properties.VersionId);
        Assert.Equal(new DateTimeOffset(2026, 3, 4, 5, 6, 7, TimeSpan.Zero), properties.LastModified);
        Assert.Equal(S3StorageClass.Glacier, properties.StorageClass);
        Assert.Equal(ServerSideEncryptionMethod.AWSKMS, properties.ServerSideEncryption);
        Assert.Equal("synthetic-key", properties.KmsKeyId);
        Assert.Equal(3, properties.TagCount);
        Assert.Equal(4, properties.PartsCount);
        Assert.True(properties.RestoreInProgress);
        Assert.Equal("billing", properties.Metadata["owner"]);
    }

    [Fact]
    public async Task GetPropertiesAsync_ObjectMissing_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Not Found") { StatusCode = HttpStatusCode.NotFound });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.GetPropertiesAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal(HttpStatusCode.NotFound, error.StatusCode);
    }

    [Fact]
    public async Task ExistsAsync_ObjectExists_ReturnsTrue()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse());

        Assert.True(await _client.ExistsAsync(_faker.BucketName(), _faker.Key()));
    }

    [Fact]
    public async Task ExistsAsync_NotFound_ReturnsFalse()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Not Found") { StatusCode = HttpStatusCode.NotFound });

        Assert.False(await _client.ExistsAsync(_faker.BucketName(), _faker.Key()));
    }

    [Fact]
    public async Task ExistsAsync_AccessDenied_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Forbidden") { StatusCode = HttpStatusCode.Forbidden });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.ExistsAsync(_faker.BucketName(), _faker.Key()));

        Assert.Equal(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [Fact]
    public async Task GetAttributesAsync_ObjectExists_ReturnsAttributes()
    {
        GetObjectAttributesRequest? sent = null;
        _sdk.Setup(s => s.GetObjectAttributesAsync(It.IsAny<GetObjectAttributesRequest>(), CancellationToken.None))
            .Callback<GetObjectAttributesRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetObjectAttributesResponse
            {
                ObjectSize = 512,
                ETag = "abc",
                StorageClass = S3StorageClass.Standard,
                Checksum = new Checksum { ChecksumCRC64NVME = "AAAAAAAAAAA=" },
                ObjectParts = new GetObjectAttributesParts { TotalPartsCount = 2 },
            });

        var attributes = await _client.GetAttributesAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal(5, sent!.ObjectAttributes.Count);
        Assert.Equal(512, attributes.Size);
        Assert.Equal("\"abc\"", attributes.ETag);
        Assert.Equal(S3StorageClass.Standard, attributes.StorageClass);
        Assert.Equal("AAAAAAAAAAA=", Assert.Single(attributes.Checksums, c => c.Key == "CRC64NVME").Value);
        Assert.Equal(2, attributes.PartsCount);
    }

    [Fact]
    public async Task GetAttributesAsync_QuotedETag_KeepsItAsIs()
    {
        _sdk.Setup(s => s.GetObjectAttributesAsync(It.IsAny<GetObjectAttributesRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectAttributesResponse { ETag = "\"abc\"" });

        var attributes = await _client.GetAttributesAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal("\"abc\"", attributes.ETag);
    }

    [Theory]
    [InlineData("", "key")]
    [InlineData("bucket", "")]
    public async Task PropertyMethods_BlankBucketOrKey_ThrowArgumentException(string bucket, string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetPropertiesAsync(bucket, key));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.ExistsAsync(bucket, key));
        await Assert.ThrowsAsync<ArgumentException>(() => _client.GetAttributesAsync(bucket, key));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task ExistsAsync_VersionId_SendsIt()
    {
        GetObjectMetadataRequest? sent = null;
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .Callback<GetObjectMetadataRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new GetObjectMetadataResponse());

        await _client.ExistsAsync(_faker.BucketName(), _faker.Key(), "v4");

        Assert.Equal("v4", sent!.VersionId);
    }

    [Fact]
    public async Task GetAttributesAsync_SeveralChecksums_ReturnsEachByAlgorithm()
    {
        _sdk.Setup(s => s.GetObjectAttributesAsync(It.IsAny<GetObjectAttributesRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectAttributesResponse
            {
                Checksum = new Checksum { ChecksumCRC32 = "crc32", ChecksumSHA256 = "sha256", ChecksumSHA1 = "" },
            });

        var attributes = await _client.GetAttributesAsync(_faker.BucketName(), _faker.Key());

        Assert.Equal(new Dictionary<string, string> { ["CRC32"] = "crc32", ["SHA256"] = "sha256" },
            attributes.Checksums);
        Assert.Null(attributes.PartsCount);
    }

    [Fact]
    public async Task GetPropertiesAsync_NoMetadata_ReturnsEmptyMetadata()
    {
        _sdk.Setup(s => s.GetObjectMetadataAsync(It.IsAny<GetObjectMetadataRequest>(), CancellationToken.None))
            .ReturnsAsync(new GetObjectMetadataResponse());

        var properties = await _client.GetPropertiesAsync(_faker.BucketName(), _faker.Key());

        Assert.Empty(properties.Metadata);
        Assert.Equal(0, properties.TagCount);
        Assert.Null(properties.LastModified);
    }

    [Fact]
    public async Task PropertyMethods_Cancelled_SendNothing()
    {
        var cancelled = new CancellationToken(true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetPropertiesAsync(_faker.BucketName(), _faker.Key(), null, cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.ExistsAsync(_faker.BucketName(), _faker.Key(), null, cancelled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.GetAttributesAsync(_faker.BucketName(), _faker.Key(), null, cancelled));

        _sdk.VerifyNoOtherCalls();
    }
}
