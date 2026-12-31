using System.Runtime.CompilerServices;

namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public IAsyncEnumerable<S3ObjectDetails> GetObjectsAsync(string bucketName, string? prefix = null,
        CancellationToken cancellationToken = default)
    {
        // Checked here, not inside the iterator, so a bad name fails at the call and not on first enumeration.
        S3ArgumentGuard.BucketName(bucketName);
        return GetObjectPagesAsync(bucketName, prefix, cancellationToken);
    }

    private async IAsyncEnumerable<S3ObjectDetails> GetObjectPagesAsync(string bucketName, string? prefix,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = ListObjectsV2RequestMapper.ToListObjectsV2Request(bucketName, prefix);
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var page = await S3RequestExecutor
                .ExecuteAsync(() => _client.ListObjectsV2Async(request, cancellationToken))
                .ConfigureAwait(false);

            foreach (var item in page.S3Objects ?? [])
                yield return S3ObjectDetailsMapper.ToS3ObjectDetails(item);

            if (page.IsTruncated != true || string.IsNullOrEmpty(page.NextContinuationToken))
                yield break;
            request.ContinuationToken = page.NextContinuationToken;
        }
    }
}
