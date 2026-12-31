namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="DeleteObjectsRequest"/> for one batch of keys.
/// </summary>
internal static class DeleteObjectsRequestMapper
{
    internal static DeleteObjectsRequest ToDeleteObjectsRequest(string bucketName, IEnumerable<string> keys) =>
        new() { BucketName = bucketName, Objects = keys.Select(key => new KeyVersion { Key = key }).ToList() };
}
