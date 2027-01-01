namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string bucketName, string key,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectTaggingRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.GetObjectTaggingAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return (response.Tagging ?? []).ToReadOnlyDictionary();
    }

    /// <inheritdoc />
    public async Task SetTagsAsync(string bucketName, string key, IDictionary<string, string> tags,
        string? versionId = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        ArgumentNullException.ThrowIfNull(tags);
        S3ArgumentGuard.Tags(tags, nameof(tags));
        cancellationToken.ThrowIfCancellationRequested();

        var request = new PutObjectTaggingRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            Tagging = new Tagging { TagSet = tags.ToTagSet() },
        };
        await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectTaggingAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteTagsAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new DeleteObjectTaggingRequest { BucketName = bucketName, Key = key, VersionId = versionId };
        await S3RequestExecutor.ExecuteAsync(() => _client.DeleteObjectTaggingAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }
}
