namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="RestoreObjectRequest"/> for an archived object.
/// </summary>
internal static class RestoreObjectRequestMapper
{
    internal static RestoreObjectRequest ToRestoreObjectRequest(string bucketName, string key, int days,
        S3RestoreOptions? options)
    {
        var request = new RestoreObjectRequest
        {
            BucketName = bucketName,
            Key = key,
            Days = days,
            VersionId = options?.VersionId,
        };
        // Tier is the S3 Glacier job tier of a normal restore; RetrievalTier belongs to S3 Select restores.
        if (options?.Tier is { } tier)
            request.Tier = tier;
        return request;
    }
}
