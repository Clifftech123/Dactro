namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="S3Object"/> into <see cref="S3ObjectDetails"/>.
/// </summary>
internal static class S3ObjectDetailsMapper
{
    internal static S3ObjectDetails ToS3ObjectDetails(S3Object item) =>
        new(item.Key, item.Size ?? 0, item.LastModified.ToUtcDateTimeOffset(), item.ETag);
}
