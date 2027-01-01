using System.Runtime.CompilerServices;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;
using Moq;

namespace Dactro.S3.UnitTests;

public sealed class S3StorageClientPresignedUrlsTests
{
    private readonly Faker _faker = FakerExtensions.Seeded(3005);
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly S3StorageClient _client;

    public S3StorageClientPresignedUrlsTests() => _client = new S3StorageClient(_sdk.Object);

    [Fact]
    public async Task GenerateDownloadUrlAsync_ValidExpiry_SignsGetUntilExpiry()
    {
        var bucket = _faker.BucketName();
        var key = _faker.Key();
        var expiresIn = TimeSpan.FromMinutes(_faker.Random.Int(1, 60));
        var request = Capture("https://synthetic.example/get");
        var before = DateTime.UtcNow;

        var url = await _client.GenerateDownloadUrlAsync(bucket, key, expiresIn);

        // Compared as text: the URL must be exactly the one AWS signed.
        Assert.Equal("https://synthetic.example/get", url.OriginalString);
        Assert.Equal(HttpVerb.GET, request.Value!.Verb);
        Assert.Equal(bucket, request.Value.BucketName);
        Assert.Equal(key, request.Value.Key);
        Assert.InRange(request.Value.Expires!.Value, before + expiresIn, DateTime.UtcNow + expiresIn);
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_ValidExpiry_SignsPut()
    {
        var request = Capture("https://synthetic.example/put");

        await _client.GenerateUploadUrlAsync(_faker.BucketName(), _faker.Key(), TimeSpan.FromHours(1));

        Assert.Equal(HttpVerb.PUT, request.Value!.Verb);
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_SevenDays_IsAccepted()
    {
        Capture("https://synthetic.example/get");

        await _client.GenerateDownloadUrlAsync(_faker.BucketName(), _faker.Key(), TimeSpan.FromDays(7));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-60)]
    [InlineData(7 * 24 * 60 * 60 + 1)]
    public async Task GenerateDownloadUrlAsync_ExpiryOutOfRange_ThrowsArgumentOutOfRangeException(int seconds)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _client.GenerateUploadUrlAsync(_faker.BucketName(), _faker.Key(), TimeSpan.FromSeconds(seconds)));

        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateUrlAsync_BlankNamesOrCancelled_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _client.GenerateDownloadUrlAsync("", _faker.Key(), TimeSpan.FromMinutes(5)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _client.GenerateDownloadUrlAsync(
            _faker.BucketName(), _faker.Key(), TimeSpan.FromMinutes(5), cancellationToken: new CancellationToken(true)));

        _sdk.VerifyNoOtherCalls();
    }

    private StrongBox<GetPreSignedUrlRequest> Capture(string url)
    {
        var captured = new StrongBox<GetPreSignedUrlRequest>();
        _sdk.Setup(s => s.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>()))
            .Callback<GetPreSignedUrlRequest>(request => captured.Value = request)
            .ReturnsAsync(url);
        return captured;
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_SignedUrlWithDotSegments_ReturnsItUnchanged()
    {
        const string signed = "https://synthetic.example/bucket/users/42/../admin/report.txt?X-Amz-Signature=abc";
        _sdk.Setup(s => s.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>())).ReturnsAsync(signed);

        var url = await _client.GenerateDownloadUrlAsync(_faker.BucketName(), "users/42/../admin/report.txt",
            TimeSpan.FromMinutes(5));

        Assert.Equal(signed, url.OriginalString);
        Assert.Equal("/bucket/users/42/../admin/report.txt", url.AbsolutePath);
    }
}
