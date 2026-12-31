using System.Net;
using Amazon.Runtime;

namespace Dactro.S3;

public sealed partial class S3StorageClient
{
    /// <inheritdoc />
    public async Task DeleteAsync(string bucketName, string key, S3DeleteOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        S3ArgumentGuard.Key(key);
        cancellationToken.ThrowIfCancellationRequested();

        var request = DeleteObjectRequestMapper.ToDeleteObjectRequest(bucketName, key, options?.VersionId,
            options?.IfMatch);
        try
        {
            await _client.DeleteObjectAsync(request, cancellationToken).ConfigureAwait(false);
        }
        // Delete promises nothing happens for a missing object. A missing bucket is still an error.
        catch (AmazonS3Exception error) when (error.StatusCode == HttpStatusCode.NotFound
            && error.ErrorCode == "NoSuchKey")
        {
        }
        catch (AmazonServiceException error)
        {
            throw new AwsServiceException(error);
        }
    }

    /// <inheritdoc />
    public async Task<S3DeleteManyResult> DeleteManyAsync(string bucketName, IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        S3ArgumentGuard.BucketName(bucketName);
        ArgumentNullException.ThrowIfNull(keys);
        var all = keys.ToList();
        foreach (var key in all)
            S3ArgumentGuard.Key(key, nameof(keys));

        var responses = new List<DeleteObjectsResponse>();
        foreach (var batch in all.Chunk(S3ArgumentGuard.MaxKeysPerDelete))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var request = DeleteObjectsRequestMapper.ToDeleteObjectsRequest(bucketName, batch);
            try
            {
                responses.Add(await _client.DeleteObjectsAsync(request, cancellationToken).ConfigureAwait(false));
            }
            // The SDK throws this when only some keys failed; its response still lists each key.
            catch (DeleteObjectsException partial)
            {
                responses.Add(partial.Response);
            }
            catch (AmazonServiceException error)
            {
                throw new AwsServiceException(error);
            }
        }

        return S3DeleteManyResultMapper.ToS3DeleteManyResult(responses);
    }
}
