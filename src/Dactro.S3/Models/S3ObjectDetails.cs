namespace Dactro.S3;

/// <summary>
/// The details of one object in a bucket.
/// </summary>
/// <param name="Key">
/// The key of the object.
/// </param>
/// <param name="Size">
/// The size of the object in bytes.
/// </param>
/// <param name="LastModified">
/// When the object was last written, or <c>null</c> when AWS did not return it.
/// </param>
/// <param name="ETag">
/// The entity tag of the object, which changes when its content changes.
/// </param>
public sealed record S3ObjectDetails(string Key, long Size, DateTimeOffset? LastModified, string? ETag);
