using System.Net;
using Dactro.S3.IntegrationTests.Infrastructure;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests;

public sealed class S3StorageClientPresignedUrlsTests(AwsEmulator emulator) : S3BucketTestBase(emulator)
{
    private readonly HttpClient _http = emulator.CreateHttpClient();

    [Fact]
    public async Task GenerateDownloadUrlAsync_ObjectExists_UrlDownloadsItWithoutCredentials()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("shared"));

        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));

        Assert.Equal("shared", await _http.GetStringAsync(url));
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_NewKey_UrlUploadsWithoutCredentials()
    {
        var key = NewKey();

        var url = await Client.GenerateUploadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));
        using var response = await _http.PutAsync(url, new StringContent("uploaded"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("uploaded", await ReadAsync(key));
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_UrlChanged_IsRejected()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("shared"));
        var other = NewKey();
        await Client.UploadAsync(BucketName, other, Content("private"));

        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));
        var tampered = new Uri(url.ToString().Replace(Uri.EscapeDataString(key).Replace("%2F", "/"),
            Uri.EscapeDataString(other).Replace("%2F", "/")));
        using var response = await _http.GetAsync(tampered);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_Expired_IsRejected()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("short-lived"));

        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromSeconds(1));
        await Task.Delay(TimeSpan.FromSeconds(2.5));
        using var response = await _http.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_ObjectMissing_UrlReturnsNotFound()
    {
        var url = await Client.GenerateDownloadUrlAsync(BucketName, NewKey(), TimeSpan.FromMinutes(5));
        using var response = await _http.GetAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_UsedForDownload_IsRejected()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("x"));

        var url = await Client.GenerateUploadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));
        using var response = await _http.GetAsync(url);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_ExistingKey_ReplacesObject()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("old"));

        var url = await Client.GenerateUploadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));
        using var response = await _http.PutAsync(url, new StringContent("new"));

        response.EnsureSuccessStatusCode();
        Assert.Equal("new", await ReadAsync(key));
    }

    [Theory]
    [InlineData("users/42/../admin/report.txt")]
    [InlineData("users/42/./report.txt")]
    [InlineData("../report.txt")]
    [InlineData("reports//2026.txt")]
    public async Task GenerateDownloadUrlAsync_KeyWithDotOrEmptySegments_DownloadsThatExactKey(string key)
    {
        // A decoy where the collapsed path would point, so a wrong URL cannot pass by accident.
        await Client.UploadAsync(BucketName, "users/admin/report.txt", Content("decoy"));
        await Client.UploadAsync(BucketName, key, Content("exact"));

        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));

        Assert.Equal("exact", await _http.GetStringAsync(url));
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_KeyWithDotSegments_UploadsToThatExactKey()
    {
        const string key = "users/42/../admin/upload.txt";

        var url = await Client.GenerateUploadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5));
        using var response = await _http.PutAsync(url, new StringContent("exact"));

        response.EnsureSuccessStatusCode();
        Assert.Equal("exact", await ReadAsync(key));
        Assert.False(await Client.ExistsAsync(BucketName, "users/admin/upload.txt"));
    }
}
