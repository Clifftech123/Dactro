using Amazon.S3;
using Amazon.S3.Model;
using Dactro;
using Dactro.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;
using Xunit;

public sealed class UploadTests : IDisposable
{
    private readonly Mock<IAmazonS3> _sdk = new(MockBehavior.Strict);
    private readonly IHost _host;
    private readonly BucketOperations _bucket;

    public UploadTests()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration["Files:Docs"] = "synthetic-docs";
        builder.Services.AddSingleton<IAmazonS3>(_sdk.Object);
        builder.Services.AddDactro(builder.Configuration).AddS3<Settings>("Files");
        _host = builder.Build();
        _bucket = _host.Services.GetRequiredService<IS3Storage<Settings>>().Bucket(x => x.Docs);
    }

    public sealed class Settings { public string Docs { get; set; } = ""; }

    [Fact]
    public async Task MapsRequestAndPreservesNativeResponse()
    {
        using var cancellation = new CancellationTokenSource();
        using var data = new MemoryStream([1, 2, 3]);
        data.Position = 1;
        var response = new PutObjectResponse();
        _sdk.Setup(x => x.PutObjectAsync(It.Is<PutObjectRequest>(r =>
            r.Key == "a/b" && r.BucketName == "synthetic-docs" && r.InputStream == data &&
            !r.AutoCloseStream && !r.AutoResetStreamPosition), cancellation.Token)).ReturnsAsync(response);
        Assert.Same(response, await _bucket.UploadAsync("a/b", data, cancellation.Token));
        Assert.True(data.CanRead);
        Assert.Equal(1, data.Position);
    }

    [Fact]
    public async Task CancelledBeforeDispatch()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _bucket.UploadAsync("key", Stream.Null, new CancellationToken(true)));
        _sdk.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RejectsBlankKeys(string key)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _bucket.UploadAsync(key, Stream.Null));
        _sdk.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task PreservesSdkFailure()
    {
        var error = new AmazonS3Exception("synthetic failure");
        _sdk.Setup(x => x.PutObjectAsync(It.IsAny<PutObjectRequest>(), CancellationToken.None)).ThrowsAsync(error);
        Assert.Same(error, await Assert.ThrowsAsync<AmazonS3Exception>(() => _bucket.UploadAsync("key", Stream.Null)));
    }

    public void Dispose() => _host.Dispose();
}
