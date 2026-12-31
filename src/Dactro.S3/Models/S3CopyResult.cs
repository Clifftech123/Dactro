namespace Dactro.S3;

/// <summary>
/// What AWS returned for a copied object.
/// </summary>
/// <param name="ETag">
/// The entity tag of the copy.
/// </param>
/// <param name="VersionId">
/// The version ID of the copy, or <c>null</c> when the destination bucket has no versioning.
/// </param>
/// <param name="SourceVersionId">
/// The version of the source that was copied, or <c>null</c> when the source bucket has no versioning.
/// </param>
public sealed record S3CopyResult(string? ETag, string? VersionId, string? SourceVersionId);
