namespace Dactro.S3;

/// <summary>
/// The attributes AWS keeps for an object: its size, ETag, storage class, checksum and parts.
/// </summary>
public sealed class S3ObjectAttributes
{
    /// <summary>
    /// Gets the size of the object in bytes.
    /// </summary>
    public long? Size { get; init; }

    /// <summary>
    /// Gets the entity tag of the object, which changes when its content changes. It is in quotes, like every other
    /// ETag, so it can be compared with them and sent back as a condition.
    /// </summary>
    public string? ETag { get; init; }

    /// <summary>
    /// Gets when the object was last written, or <c>null</c> when AWS did not return it.
    /// </summary>
    public DateTimeOffset? LastModified { get; init; }

    /// <summary>
    /// Gets the version ID of the object, or <c>null</c> when the bucket has no versioning.
    /// </summary>
    public string? VersionId { get; init; }

    /// <summary>
    /// Gets the <see cref="S3StorageClass"/> of the object.
    /// </summary>
    public S3StorageClass? StorageClass { get; init; }

    /// <summary>
    /// Gets the checksums AWS stored for the object, by algorithm name such as <c>CRC64NVME</c>, encoded in
    /// Base64.
    /// </summary>
    public IReadOnlyDictionary<string, string> Checksums { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets the number of parts, when the object was uploaded in parts.
    /// </summary>
    public int? PartsCount { get; init; }
}
