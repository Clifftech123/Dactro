namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="DeleteObjectRequest"/>.
/// </summary>
internal static class DeleteObjectRequestMapper
{
    internal static DeleteObjectRequest ToDeleteObjectRequest(string bucketName, string key, string? versionId,
        string? ifMatch) =>
        new() { BucketName = bucketName, Key = key, VersionId = versionId, IfMatch = ifMatch };
}
