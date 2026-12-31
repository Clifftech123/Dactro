namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3UploadResult> UploadAsync(string bucketName, string key, Stream content,
        S3UploadOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        S3ArgumentGuard.Content(content);
        options ??= new S3UploadOptions();
        S3ArgumentGuard.Tags(options.Tags, nameof(options));
        S3ArgumentGuard.Conditions(options.Overwrite, options.IfMatch, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var request = PutObjectRequestMapper.ToPutObjectRequest(bucketName, key, content, options);
        var response = await S3RequestExecutor.ExecuteAsync(() => _client.PutObjectAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3UploadResultMapper.ToS3UploadResult(response);
    }
}
