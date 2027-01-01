namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<byte[]> GetTorrentAsync(string bucketName, string key,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = new GetObjectTorrentRequest { BucketName = bucketName, Key = key };
        using var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.GetObjectTorrentAsync(request, cancellationToken))
            .ConfigureAwait(false);
        using var torrent = new MemoryStream();
        await response.ResponseStream.CopyToAsync(torrent, cancellationToken).ConfigureAwait(false);
        return torrent.ToArray();
    }
}
