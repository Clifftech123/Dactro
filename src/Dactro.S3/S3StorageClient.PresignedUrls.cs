namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public Task<Uri> GenerateDownloadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        CancellationToken cancellationToken = default) =>
        GeneratePresignedUrlAsync(bucketName, key, expiresIn, HttpVerb.GET, cancellationToken);

    /// <inheritdoc />
    public Task<Uri> GenerateUploadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        CancellationToken cancellationToken = default) =>
        GeneratePresignedUrlAsync(bucketName, key, expiresIn, HttpVerb.PUT, cancellationToken);

    private async Task<Uri> GeneratePresignedUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        HttpVerb verb, CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.ExpiresIn(expiresIn);
        cancellationToken.ThrowIfCancellationRequested();

        var request = GetPreSignedUrlRequestMapper.ToGetPreSignedUrlRequest(bucketName, key, expiresIn, verb);
        var url = await S3RequestExecutor.ExecuteAsync(() => _client.GetPreSignedURLAsync(request))
            .ConfigureAwait(false);
        // The signature covers the path exactly as signed. Uri would collapse "." and ".." segments, which are valid in
        // S3 keys, and point the URL at another key whose signature then fails.
        return new Uri(url, new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });
    }
}
