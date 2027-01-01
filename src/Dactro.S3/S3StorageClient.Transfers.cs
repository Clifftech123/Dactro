namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task DownloadToAsync(string bucketName, string key, string filePath,
        S3DownloadToOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        options ??= new S3DownloadToOptions();
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        using var transfer = CreateTransferUtility(options.Transfer);
        var request = TransferUtilityDownloadRequestMapper.ToTransferUtilityDownloadRequest(bucketName, key,
            filePath, options.VersionId, options.IfMatch, options.Transfer);
        await S3RequestExecutor.ExecuteAsync(() => transfer.DownloadWithResponseAsync(request, cancellationToken))
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<S3Download> OpenReadAsync(string bucketName, string key, S3OpenReadOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        options ??= new S3OpenReadOptions();
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        // The stream keeps reading parts after this method returns, so the TransferUtility is not disposed here.
        var transfer = CreateTransferUtility(options.Transfer);
        var request = TransferUtilityOpenStreamRequestMapper.ToTransferUtilityOpenStreamRequest(bucketName, key,
            options);
        var response = await S3RequestExecutor
            .ExecuteAsync(() => transfer.OpenStreamWithResponseAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return new S3Download(response);
    }

    /// <inheritdoc />
    public async Task<long> UploadDirectoryAsync(string bucketName, string directoryPath,
        S3UploadDirectoryOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        if (!Directory.Exists(directoryPath))
            throw new DirectoryNotFoundException($"The directory '{directoryPath}' does not exist.");
        options ??= new S3UploadDirectoryOptions();
        ArgumentException.ThrowIfNullOrWhiteSpace(options.SearchPattern, nameof(options));
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        using var transfer = CreateTransferUtility(options.Transfer);
        var request = TransferUtilityUploadDirectoryRequestMapper.ToTransferUtilityUploadDirectoryRequest(bucketName,
            directoryPath, options);
        var response = await S3RequestExecutor
            .ExecuteAsync(() => transfer.UploadDirectoryWithResponseAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return response.ObjectsUploaded;
    }

    /// <inheritdoc />
    public async Task<long> DownloadDirectoryAsync(string bucketName, string prefix, string directoryPath,
        S3DownloadDirectoryOptions? options = null, CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        options ??= new S3DownloadDirectoryOptions();
        S3ArgumentGuard.Transfer(options.Transfer, nameof(options));
        cancellationToken.ThrowIfCancellationRequested();

        var root = Path.GetFullPath(directoryPath);
        var downloaded = 0L;
        // Files download in parallel, and each one in a single stream of parts, so at most MaximumConcurrency
        // requests are in flight.
        var perObject = new S3TransferOptions
        {
            MultipartThreshold = options.Transfer.MultipartThreshold,
            PartSize = options.Transfer.PartSize,
            MaximumConcurrency = 1,
        };
        using var transfer = CreateTransferUtility(perObject);
        await Parallel.ForEachAsync(GetObjectsAsync(bucketName, prefix, cancellationToken),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = options.Transfer.MaximumConcurrency,
                CancellationToken = cancellationToken,
            },
            async (item, token) =>
            {
                // A key ending in a slash is a folder placeholder, not a file, and a key equal to the prefix has no
                // name under the directory.
                if (item.Key.EndsWith('/') || item.Key.Length == prefix.Length)
                    return;
                var filePath = S3LocalPath.ToFilePath(root, item.Key[prefix.Length..]);
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                var request = TransferUtilityDownloadRequestMapper.ToTransferUtilityDownloadRequest(bucketName,
                    item.Key, filePath, versionId: null, ifMatch: item.ETag, perObject);
                await S3RequestExecutor.ExecuteAsync(() => transfer.DownloadWithResponseAsync(request, token))
                    .ConfigureAwait(false);
                Interlocked.Increment(ref downloaded);
            }).ConfigureAwait(false);
        return downloaded;
    }

    /// <inheritdoc />
    public async Task AbortMultipartUploadsAsync(string bucketName, DateTimeOffset initiatedBefore,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        cancellationToken.ThrowIfCancellationRequested();

        using var transfer = CreateTransferUtility(new S3TransferOptions());
        await S3RequestExecutor
            .ExecuteAsync(() =>
                transfer.AbortMultipartUploadsAsync(bucketName, initiatedBefore.UtcDateTime, cancellationToken))
            .ConfigureAwait(false);
    }
}
