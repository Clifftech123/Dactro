namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public IAsyncEnumerable<S3ObjectVersionDetails> GetObjectVersionsAsync(string bucketName, string? prefix = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        return GetObjectVersionPagesAsync(bucketName, prefix, cancellationToken);
    }

    private async IAsyncEnumerable<S3ObjectVersionDetails> GetObjectVersionPagesAsync(string bucketName,
        string? prefix, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = new ListVersionsRequest { BucketName = bucketName, Prefix = prefix };
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await S3RequestExecutor.ExecuteAsync(() => _client.ListVersionsAsync(request, cancellationToken))
                .ConfigureAwait(false);
            foreach (var version in page.Versions ?? [])
                yield return S3ObjectVersionDetailsMapper.ToS3ObjectVersionDetails(version);
            if (page.IsTruncated != true)
                yield break;
            request.KeyMarker = page.NextKeyMarker;
            request.VersionIdMarker = page.NextVersionIdMarker;
        }
    }
}
