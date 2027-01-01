namespace Dactro.S3;

/// <summary>
/// One version of an object, or a delete marker, in a bucket that has versioning.
/// </summary>
/// <param name="Key">
/// The key of the object.
/// </param>
/// <param name="VersionId">
/// The version ID. Objects stored before versioning was turned on have the version ID <c>null</c> as text.
/// </param>
/// <param name="IsLatest">
/// Whether this is the current version.
/// </param>
/// <param name="IsDeleteMarker">
/// Whether this is a delete marker: the version a delete left behind, which makes the object look deleted.
/// </param>
/// <param name="LastModified">
/// When the version was written.
/// </param>
public sealed record S3ObjectVersionDetails(string Key, string VersionId, bool IsLatest, bool IsDeleteMarker,
    DateTimeOffset? LastModified)
{
    /// <summary>
    /// Gets the size of the version in bytes. A delete marker has none.
    /// </summary>
    public long? Size { get; init; }

    /// <summary>
    /// Gets the entity tag of the version. A delete marker has none.
    /// </summary>
    public string? ETag { get; init; }

    /// <summary>
    /// Gets the storage class of the version. A delete marker has none.
    /// </summary>
    public S3StorageClass? StorageClass { get; init; }
}
