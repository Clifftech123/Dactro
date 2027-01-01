namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetObjectRequest"/> for a download.
/// </summary>
internal static class GetObjectRequestMapper
{
    internal static GetObjectRequest ToGetObjectRequest(string bucketName, string key, S3DownloadOptions? options)
    {
        var request = new GetObjectRequest
        {
            BucketName = bucketName,
            Key = key,
            VersionId = options?.VersionId,
            EtagToMatch = options?.IfMatch,
            EtagToNotMatch = options?.IfNoneMatch,
            ModifiedSinceDate = options?.IfModifiedSince?.UtcDateTime,
            UnmodifiedSinceDate = options?.IfUnmodifiedSince?.UtcDateTime,
            PartNumber = options?.PartNumber,
        };
        if (options?.Range is { } range)
            request.ByteRange = new ByteRange(range.Start, range.End);
        return request;
    }
}
