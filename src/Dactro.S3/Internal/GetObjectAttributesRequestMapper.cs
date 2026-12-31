namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetObjectAttributesRequest"/>, asking for every attribute.
/// </summary>
internal static class GetObjectAttributesRequestMapper
{
    internal static GetObjectAttributesRequest ToGetObjectAttributesRequest(string bucketName, string key,
        string? versionId) =>
        new()
        {
            BucketName = bucketName,
            Key = key,
            VersionId = versionId,
            ObjectAttributes =
            [
                ObjectAttributes.ETag,
                ObjectAttributes.Checksum,
                ObjectAttributes.ObjectParts,
                ObjectAttributes.StorageClass,
                ObjectAttributes.ObjectSize,
            ],
        };
}
