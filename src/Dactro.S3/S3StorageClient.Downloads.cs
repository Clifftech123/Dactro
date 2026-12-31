namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3Download> DownloadAsync(string bucketName, string key, S3DownloadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        if (options?.Range is { } range)
            S3ArgumentGuard.Range(range, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = GetObjectRequestMapper.ToGetObjectRequest(bucketName, key, options);
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.GetObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return new S3Download(response);
    }
}
