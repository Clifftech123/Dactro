namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="ListObjectsV2Request"/> for the first page of a listing.
/// </summary>
internal static class ListObjectsV2RequestMapper
{
    internal static ListObjectsV2Request ToListObjectsV2Request(string bucketName, string? prefix) =>
        new() { BucketName = bucketName, Prefix = prefix };
}
