namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<WebsiteConfiguration?> GetWebsiteAsync(string bucketName,
        CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetBucketWebsiteAsync(new GetBucketWebsiteRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchWebsiteConfiguration").ConfigureAwait(false);
        return response?.WebsiteConfiguration is { } website
            && (website.IndexDocumentSuffix is not null || website.RedirectAllRequestsTo is not null)
            ? website
            : null;
    }

    /// <inheritdoc />
    public Task SetWebsiteAsync(string bucketName, WebsiteConfiguration website,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(website);
        if (website.IndexDocumentSuffix is null == website.RedirectAllRequestsTo is null)
            throw new ArgumentException("A website has an index document or redirects every request, not both.",
                nameof(website));
        return SendAsync(bucketName, () => _client.PutBucketWebsiteAsync(new PutBucketWebsiteRequest
        {
            BucketName = bucketName,
            WebsiteConfiguration = website,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteWebsiteAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteBucketWebsiteAsync(new DeleteBucketWebsiteRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);
}
