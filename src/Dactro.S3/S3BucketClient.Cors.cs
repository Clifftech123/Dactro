namespace Dactro.S3;

public sealed partial class S3BucketClient
{
    /// <inheritdoc />
    public async Task<CORSConfiguration?> GetCorsAsync(string bucketName, CancellationToken cancellationToken = default)
    {
        var response = await GetOrDefaultAsync(bucketName,
            () => _client.GetCORSConfigurationAsync(new GetCORSConfigurationRequest { BucketName = bucketName },
                cancellationToken), cancellationToken, "NoSuchCORSConfiguration").ConfigureAwait(false);
        return response?.Configuration is { Rules.Count: > 0 } configuration ? configuration : null;
    }

    /// <inheritdoc />
    public Task SetCorsAsync(string bucketName, CORSConfiguration cors, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(cors);
        if (cors.Rules is not { Count: > 0 and <= 100 })
            throw new ArgumentException("A CORS configuration has 1 to 100 rules.", nameof(cors));
        return SendAsync(bucketName, () => _client.PutCORSConfigurationAsync(new PutCORSConfigurationRequest
        {
            BucketName = bucketName,
            Configuration = cors,
        }, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteCorsAsync(string bucketName, CancellationToken cancellationToken = default) =>
        SendAsync(bucketName,
            () => _client.DeleteCORSConfigurationAsync(new DeleteCORSConfigurationRequest { BucketName = bucketName },
                cancellationToken), cancellationToken);
}
