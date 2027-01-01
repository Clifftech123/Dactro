namespace Dactro.S3;

/// <summary>
/// An annotation as it is listed, without its payload.
/// </summary>
/// <param name="Name">
/// The name of the annotation.
/// </param>
/// <param name="Size">
/// The size of the payload in bytes.
/// </param>
/// <param name="ETag">
/// The entity tag of the annotation.
/// </param>
/// <param name="LastModified">
/// When the annotation was written.
/// </param>
public sealed record S3AnnotationDetails(string Name, long Size, string? ETag, DateTimeOffset? LastModified);
