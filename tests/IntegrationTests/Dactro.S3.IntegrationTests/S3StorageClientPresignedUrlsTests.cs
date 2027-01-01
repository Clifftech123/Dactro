using System.Net;
using System.Text;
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

    [Fact]
    public async Task GenerateDownloadUrlAsync_ContentDisposition_DownloadReturnsThatHeader()
    {
        var key = NewKey();
        await Client.UploadAsync(BucketName, key, Content("report"));
        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5),
            new S3DownloadUrlOptions { ContentDisposition = "attachment; filename=\"report.txt\"", ContentType = "text/plain" });
        using var http = Emulator.CreateHttpClient();

        using var response = await http.GetAsync(url);

        response.EnsureSuccessStatusCode();
        Assert.Equal("attachment; filename=\"report.txt\"", response.Content.Headers.ContentDisposition!.ToString());
        Assert.Equal("text/plain", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task GenerateDownloadUrlAsync_VersionId_DownloadsThatVersion()
    {
        await EnableVersioningAsync();
        var key = NewKey();
        var first = await Client.UploadAsync(BucketName, key, Content("first"));
        await Client.UploadAsync(BucketName, key, Content("second"));
        var url = await Client.GenerateDownloadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5),
            new S3DownloadUrlOptions { VersionId = first.VersionId });
        using var http = Emulator.CreateHttpClient();

        Assert.Equal("first", await http.GetStringAsync(url));
    }

    [Fact]
    public async Task GenerateUploadUrlAsync_SignedContentType_AcceptsOnlyThatContentType()
    {
        var key = NewKey();
        var url = await Client.GenerateUploadUrlAsync(BucketName, key, TimeSpan.FromMinutes(5),
            new S3UploadUrlOptions { ContentType = "image/png" });
        using var http = Emulator.CreateHttpClient();

        using var wrong = await http.PutAsync(url, new StringContent("x", Encoding.UTF8, "text/html"));
        using var right = await http.PutAsync(url, new ByteArrayContent([1, 2, 3])
        {
            Headers = { ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png") },
        });

        Assert.Equal(HttpStatusCode.Forbidden, wrong.StatusCode);
        right.EnsureSuccessStatusCode();
        Assert.Equal("image/png", (await Client.GetPropertiesAsync(BucketName, key)).ContentType);
    }

    [Fact]
    public async Task GeneratePresignedPostAsync_FormWithinLimits_UploadsWithContentTypeAndMetadata()
    {
        var key = NewKey();
        var options = new S3PresignedPostOptions { ContentType = "image/png", MaximumSize = 1024 };
        options.Metadata["uploader"] = "web";
        var post = await Client.GeneratePresignedPostAsync(BucketName, key, TimeSpan.FromMinutes(5), options);

        using var response = await PostFormAsync(post, post.Fields, new byte[100]);

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var properties = await Client.GetPropertiesAsync(BucketName, key);
        Assert.Equal(("image/png", 100L), (properties.ContentType, properties.ContentLength));
        Assert.Equal("web", properties.Metadata["uploader"]);
    }

    [Fact]
    public async Task GeneratePresignedPostAsync_FileLargerThanMaximum_IsRejected()
    {
        var key = NewKey();
        var post = await Client.GeneratePresignedPostAsync(BucketName, key, TimeSpan.FromMinutes(5),
            new S3PresignedPostOptions { MaximumSize = 10 });

        using var response = await PostFormAsync(post, post.Fields, new byte[11]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task GeneratePresignedPostAsync_ContentTypeChangedInTheForm_IsRejected()
    {
        var key = NewKey();
        var post = await Client.GeneratePresignedPostAsync(BucketName, key, TimeSpan.FromMinutes(5),
            new S3PresignedPostOptions { ContentType = "image/png" });
        var fields = post.Fields.ToDictionary();
        fields["Content-Type"] = "text/html";

        using var response = await PostFormAsync(post, fields, new byte[5]);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await Client.ExistsAsync(BucketName, key));
    }

    [Fact]
    public async Task GeneratePresignedPostAsync_KeyChangedInTheForm_IsRejected()
    {
        var key = NewKey();
        var post = await Client.GeneratePresignedPostAsync(BucketName, key, TimeSpan.FromMinutes(5));
        var fields = post.Fields.ToDictionary();
        fields["key"] = "somewhere/else.txt";

        using var response = await PostFormAsync(post, fields, new byte[5]);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(await Client.ExistsAsync(BucketName, "somewhere/else.txt"));
    }

    private async Task<HttpResponseMessage> PostFormAsync(S3PresignedPost post,
        IReadOnlyDictionary<string, string> fields, byte[] file)
    {
        using var http = Emulator.CreateHttpClient();
        using var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
            form.Add(new StringContent(value), name);
        // The file is the last field, as AWS requires.
        form.Add(new ByteArrayContent(file), "file", "upload.bin");
        return await http.PostAsync(post.Url, form);
    }
}
