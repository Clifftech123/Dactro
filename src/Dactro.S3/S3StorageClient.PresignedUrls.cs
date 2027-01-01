namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public Task<Uri> GenerateDownloadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        S3DownloadUrlOptions? options = null, CancellationToken cancellationToken = default)
    {
        GuardPresign(bucketName, key, expiresIn, cancellationToken);
        return SignAsync(GetPreSignedUrlRequestMapper.ToDownloadRequest(bucketName, key, expiresIn, options));
    }

    /// <inheritdoc />
    public Task<Uri> GenerateUploadUrlAsync(string bucketName, string key, TimeSpan expiresIn,
        S3UploadUrlOptions? options = null, CancellationToken cancellationToken = default)
    {
        GuardPresign(bucketName, key, expiresIn, cancellationToken);
        return SignAsync(GetPreSignedUrlRequestMapper.ToUploadRequest(bucketName, key, expiresIn, options));
    }

    /// <inheritdoc />
    public async Task<S3PresignedPost> GeneratePresignedPostAsync(string bucketName, string key, TimeSpan expiresIn,
        S3PresignedPostOptions? options = null, CancellationToken cancellationToken = default)
    {
        GuardPresign(bucketName, key, expiresIn, cancellationToken);
        if (options is { MinimumSize: < 0 } or { MaximumSize: < 0 }
            || options?.MinimumSize > options?.MaximumSize)
            throw new ArgumentException("The sizes must be 0 or more, and the minimum no more than the maximum.",
                nameof(options));

        var request = CreatePresignedPostRequestMapper.ToCreatePresignedPostRequest(bucketName, key, expiresIn,
            options);
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.CreatePresignedPostAsync(request))
            .ConfigureAwait(false);
        return new S3PresignedPost(new Uri(response.Url), response.Fields);
    }

    private static void GuardPresign(string bucketName, string key, TimeSpan expiresIn,
        CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.ExpiresIn(expiresIn);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task<Uri> SignAsync(GetPreSignedUrlRequest request)
    {
        var url = await S3RequestExecutor.ExecuteAsync(() => _client.GetPreSignedURLAsync(request))
            .ConfigureAwait(false);
        // The signature covers the path exactly as signed. Uri would collapse "." and ".." segments, which are valid in
        // S3 keys, and point the URL at another key whose signature then fails.
        return new Uri(url, new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });
    }
}
