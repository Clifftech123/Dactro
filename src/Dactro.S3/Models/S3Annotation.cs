namespace Dactro.S3;

/// <summary>
/// An annotation: a named payload of 1 byte to 1 MiB attached to an object version.
/// </summary>
/// <param name="Name">
/// The name of the annotation.
/// </param>
/// <param name="Content">
/// The payload of the annotation.
/// </param>
public sealed record S3Annotation(string Name, byte[] Content)
{
    /// <summary>
    /// Gets the entity tag of the annotation.
    /// </summary>
    public string? ETag { get; init; }

    /// <summary>
    /// Gets when the annotation was written.
    /// </summary>
    public DateTimeOffset? LastModified { get; init; }

    /// <summary>
    /// Gets the version of the object the annotation belongs to, when the bucket has versioning.
    /// </summary>
    public string? ObjectVersionId { get; init; }
}
