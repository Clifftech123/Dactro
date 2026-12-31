using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientArchivesTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(7007);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientArchivesTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task RestoreAsync_DaysTierAndVersion_SendsThemToAws()
    {
        var (bucket, key) = (_faker.BucketName(), _faker.Key());
        RestoreObjectRequest? sent = null;
        _sdk.Setup(s => s.RestoreObjectAsync(It.IsAny<RestoreObjectRequest>(), CancellationToken.None))
            .Callback<RestoreObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new RestoreObjectResponse());

        await _client.RestoreAsync(bucket, key, 3, new S3RestoreOptions { Tier = GlacierJobTier.Bulk, VersionId = "v1" });

        Assert.Equal((bucket, key, 3, "v1"), (sent!.BucketName, sent.Key, sent.Days, sent.VersionId));
        Assert.Equal(GlacierJobTier.Bulk, sent.Tier);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task RestoreAsync_FewerThanOneDay_ThrowsArgumentOutOfRangeException(int days)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _client.RestoreAsync(_faker.BucketName(), _faker.Key(), days));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RestoreAsync_NoOptions_LeavesTierToAws()
    {
        RestoreObjectRequest? sent = null;
        _sdk.Setup(s => s.RestoreObjectAsync(It.IsAny<RestoreObjectRequest>(), CancellationToken.None))
            .Callback<RestoreObjectRequest, CancellationToken>((request, _) => sent = request)
            .ReturnsAsync(new RestoreObjectResponse());

        await _client.RestoreAsync(_faker.BucketName(), _faker.Key(), 1);

        Assert.Null(sent!.Tier);
        Assert.Null(sent.VersionId);
    }

    [Fact]
    public async Task RestoreAsync_ObjectNotArchived_ThrowsAwsServiceException()
    {
        _sdk.Setup(s => s.RestoreObjectAsync(It.IsAny<RestoreObjectRequest>(), CancellationToken.None))
            .ThrowsAsync(new AmazonS3Exception("Restore is not allowed for the object's current storage class")
            {
                StatusCode = HttpStatusCode.Forbidden,
                ErrorCode = "InvalidObjectState",
            });

        var error = await Assert.ThrowsAsync<AwsServiceException>(() =>
            _client.RestoreAsync(_faker.BucketName(), _faker.Key(), 1));

        Assert.Equal("InvalidObjectState", error.ErrorCode);
    }

    [Fact]
    public async Task RestoreAsync_Cancelled_SendsNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _client.RestoreAsync(_faker.BucketName(), _faker.Key(), 1, null, new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }
}
