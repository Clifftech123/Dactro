namespace Dactro.S3;

/// <summary>
/// What AWS returned for an uploaded object.
/// </summary>
/// <param name="ETag">
/// The entity tag of the object, which changes when its content changes.
/// </param>
/// <param name="VersionId">
/// The version ID of the object, or <c>null</c> when the bucket has no versioning.
/// </param>
public sealed record S3UploadResult(string? ETag, string? VersionId);
