using System.Net;

namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task<S3ObjectProperties> GetPropertiesAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        var response = await HeadAsync(bucketName, key, versionId, cancellationToken).ConfigureAwait(false);
        return S3ObjectPropertiesMapper.ToS3ObjectProperties(response);
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await HeadAsync(bucketName, key, versionId, cancellationToken).ConfigureAwait(false);
            return true;
        }
        // A HEAD error has no body, so 404 is all AWS says: the object, or its bucket, does not exist.
        catch (AwsServiceException error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<S3ObjectAttributes> GetAttributesAsync(string bucketName, string key, string? versionId = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = GetObjectAttributesRequestMapper.ToGetObjectAttributesRequest(bucketName, key, versionId);
        var response = await S3RequestExecutor
            .ExecuteAsync(() => _client.GetObjectAttributesAsync(request, cancellationToken))
            .ConfigureAwait(false);
        return S3ObjectAttributesMapper.ToS3ObjectAttributes(response);
    }

    private Task<GetObjectMetadataResponse> HeadAsync(string bucketName, string key, string? versionId,
        CancellationToken cancellationToken)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = GetObjectMetadataRequestMapper.ToGetObjectMetadataRequest(bucketName, key, versionId);
        return S3RequestExecutor.ExecuteAsync(() => _client.GetObjectMetadataAsync(request, cancellationToken));
    }
}
