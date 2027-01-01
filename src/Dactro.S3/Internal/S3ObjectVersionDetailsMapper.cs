namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="S3ObjectVersion"/> into <see cref="S3ObjectVersionDetails"/>.
/// </summary>
internal static class S3ObjectVersionDetailsMapper
{
    internal static S3ObjectVersionDetails ToS3ObjectVersionDetails(S3ObjectVersion version)
    {
        var isDeleteMarker = version.IsDeleteMarker == true;
        return new S3ObjectVersionDetails(version.Key, version.VersionId, version.IsLatest == true, isDeleteMarker,
            version.LastModified.ToUtcDateTimeOffset())
        {
            Size = isDeleteMarker ? null : version.Size,
            ETag = isDeleteMarker ? null : version.ETag,
            StorageClass = isDeleteMarker ? null : version.StorageClass,
        };
    }
}
