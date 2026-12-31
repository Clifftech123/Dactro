using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Bogus;
using Dactro.Testing;

namespace Dactro.S3.IntegrationTests.Infrastructure;

/// <summary>
/// Gives each test class a bucket of its own on the shared emulator, and removes it, with every version, afterwards.
/// </summary>
[Collection(AwsEmulatorCollection.Name)]
public abstract class S3BucketTestBase(AwsEmulator emulator) : IAsyncLifetime
{
    protected Faker Faker { get; } = new();

    protected AwsEmulator Emulator { get; } = emulator;

    protected IAmazonS3 Sdk { get; } = emulator.CreateS3Client();

    protected S3StorageClient Client { get; private set; } = null!;

    protected string BucketName { get; } = $"dactro-it-{Guid.NewGuid():N}";

    public virtual async Task InitializeAsync()
    {
        await Sdk.PutBucketAsync(BucketName);
        Client = new S3StorageClient(Sdk);
    }

    public async Task DisposeAsync()
    {
        await EmptyAndDeleteBucketAsync(BucketName);
        Sdk.Dispose();
    }

    protected string NewKey() => Faker.Key();

    protected static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    protected async Task<string> ReadAsync(string key, string? versionId = null)
    {
        await using var download = await Client.DownloadAsync(BucketName, key,
            new S3DownloadOptions { VersionId = versionId });
        return await new StreamReader(download.Content).ReadToEndAsync();
    }

    protected Task EnableVersioningAsync() =>
        Sdk.PutBucketVersioningAsync(new PutBucketVersioningRequest
        {
            BucketName = BucketName,
            VersioningConfig = new S3BucketVersioningConfig { Status = VersionStatus.Enabled },
        });

    protected async Task<string> CreateBucketAsync()
    {
        var name = $"dactro-it-{Guid.NewGuid():N}";
        await Sdk.PutBucketAsync(name);
        _extraBuckets.Add(name);
        return name;
    }

    private readonly List<string> _extraBuckets = [];

    private async Task EmptyAndDeleteBucketAsync(string bucketName)
    {
        foreach (var extra in _extraBuckets)
            await EmptyAndDeleteAsync(extra);
        await EmptyAndDeleteAsync(bucketName);
    }

    private async Task EmptyAndDeleteAsync(string bucketName)
    {
        var request = new ListVersionsRequest { BucketName = bucketName };
        ListVersionsResponse page;
        do
        {
            page = await Sdk.ListVersionsAsync(request);
            foreach (var version in page.Versions ?? [])
                await Sdk.DeleteObjectAsync(bucketName, version.Key, version.VersionId);
            request.KeyMarker = page.NextKeyMarker;
            request.VersionIdMarker = page.NextVersionIdMarker;
        }
        while (page.IsTruncated == true);
        await Sdk.DeleteBucketAsync(bucketName);
    }
}
