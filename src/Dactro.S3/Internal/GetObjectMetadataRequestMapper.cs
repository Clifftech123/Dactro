namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetObjectMetadataRequest"/>, which sends a HEAD request for an object.
/// </summary>
internal static class GetObjectMetadataRequestMapper
{
    internal static GetObjectMetadataRequest ToGetObjectMetadataRequest(string bucketName, string key,
        string? versionId) =>
        new() { BucketName = bucketName, Key = key, VersionId = versionId };
}
