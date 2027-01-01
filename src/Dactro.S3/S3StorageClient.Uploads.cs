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
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        // Content of known length below the threshold goes in one request. Larger content, and content whose length
        // is unknown, goes in parts through the AWS SDK's TransferUtility, which aborts the upload if it fails.
        if (content.CanSeek && content.Length - content.Position < options.Transfer.MultipartThreshold)
        {
            var request = PutObjectRequestMapper.ToPutObjectRequest(bucketName, key, content, options);
            var response = await S3RequestExecutor
                .ExecuteAsync(() => _client.PutObjectAsync(request, cancellationToken))
                .ConfigureAwait(false);
            return S3UploadResultMapper.ToS3UploadResult(response);
        }

        using var transfer = CreateTransferUtility(options.Transfer);
        var transferRequest =
            TransferUtilityUploadRequestMapper.ToTransferUtilityUploadRequest(bucketName, key, content, options);
        var result = await S3RequestExecutor
            .ExecuteAsync(() => transfer.UploadWithResponseAsync(transferRequest, cancellationToken))
            .ConfigureAwait(false);
        return S3UploadResultMapper.ToS3UploadResult(result);
    }

    private TransferUtility CreateTransferUtility(S3TransferOptions options) =>
        // The client is shared, so the TransferUtility built around it does not dispose it.
        new(_client, TransferUtilityConfigMapper.ToTransferUtilityConfig(options));
}
