using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientTransfersTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(1111);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientTransfersTests() => _client = new S3StorageClient(_sdk.Object);

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task DownloadToAsync_BlankFilePath_ThrowsArgumentException(string filePath)
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.DownloadToAsync(_faker.BucketName(), _faker.Key(), filePath));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task OpenReadAsync_PartSizeBelow5Mebibytes_ThrowsArgumentException()
    {
        var options = new S3OpenReadOptions();
        options.Transfer.PartSize = 1024;

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.OpenReadAsync(_faker.BucketName(), _faker.Key(), options));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UploadDirectoryAsync_DirectoryMissing_ThrowsDirectoryNotFoundException()
    {
        var missing = Path.Combine(Path.GetTempPath(), $"dactro-missing-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() =>
            _client.UploadDirectoryAsync(_faker.BucketName(), missing));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task DownloadDirectoryAsync_NullPrefix_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _client.DownloadDirectoryAsync(_faker.BucketName(), null!, Path.GetTempPath()));

        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("in/../../escaped.txt")]
    [InlineData("in/sub/../../../escaped.txt")]
    public async Task DownloadDirectoryAsync_KeyLeadingOutside_ThrowsBeforeDownloading(string key)
    {
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListObjectsV2Response
            {
                S3Objects = [new S3Object { Key = key, Size = 3, ETag = "\"e\"" }],
                IsTruncated = false,
            });
        var target = Path.Combine(Path.GetTempPath(), $"dactro-target-{Guid.NewGuid():N}");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _client.DownloadDirectoryAsync(_faker.BucketName(), "in/", target));

        // The strict mock would fail on any GetObject; nothing was written either.
        Assert.False(Directory.Exists(target));
    }

    [Fact]
    public async Task DownloadDirectoryAsync_OnlyFolderPlaceholders_DownloadsNothing()
    {
        _sdk.Setup(s => s.ListObjectsV2Async(It.IsAny<ListObjectsV2Request>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ListObjectsV2Response
            {
                S3Objects = [new S3Object { Key = "in/folder/", Size = 0 }],
                IsTruncated = false,
            });

        var downloaded = await _client.DownloadDirectoryAsync(_faker.BucketName(), "in/", Path.GetTempPath());

        Assert.Equal(0, downloaded);
    }

    [Fact]
    public async Task AbortMultipartUploadsAsync_BlankBucket_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.AbortMultipartUploadsAsync(" ", DateTimeOffset.UtcNow));

        _sdk.VerifyNoOtherCalls();
    }
}
