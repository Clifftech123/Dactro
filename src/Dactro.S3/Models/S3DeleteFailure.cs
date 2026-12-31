namespace Dactro.S3;

/// <summary>
/// A key that <see cref="IS3StorageClient.DeleteManyAsync"/> could not delete.
/// </summary>
/// <param name="Key">
/// The key of the object.
/// </param>
/// <param name="ErrorCode">
/// The error code AWS returned, such as <c>AccessDenied</c>.
/// </param>
/// <param name="Message">
/// The message AWS returned.
/// </param>
public sealed record S3DeleteFailure(string Key, string? ErrorCode, string? Message);
