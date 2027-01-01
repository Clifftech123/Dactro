namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetTagsAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketTaggingAsync(new GetBucketTaggingRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchTagSet").ConfigureAwait(false);
        return (response?.TagSet ?? []).ToReadOnlyDictionary();
    }

    /// <inheritdoc />
    public Task SetTagsAsync(string bucketName, IDictionary<string, string> tags,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tags);
        S3ArgumentGuard.Tags(tags, nameof(tags), S3ArgumentGuard.MaxBucketTags);
        // AWS rejects an empty tag set, so no tags means deleting them.
        if (tags.Count == 0)
            return DeleteTagsAsync(bucketName, cancellationToken);
        return SendAsync(bucketName, () => _client.PutBucketTaggingAsync(new PutBucketTaggingRequest
        {
            BucketName = bucketName,
            TagSet = tags.ToTagSet(),
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteTagsAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteBucketTaggingAsync(new DeleteBucketTaggingRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);
}
