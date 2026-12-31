namespace Dactro.S3;

/// <summary>
/// What happened to each key of <see cref="IS3StorageClient.DeleteManyAsync"/>. AWS reports each key separately,
/// so some can fail while the rest are deleted.
/// </summary>
/// <param name="Deleted">
/// The keys that were deleted, or that did not exist.
/// </param>
/// <param name="Failed">
/// The keys that were not deleted, with the reason AWS gave.
/// </param>
public sealed record S3DeleteManyResult(IReadOnlyList<string> Deleted, IReadOnlyList<S3DeleteFailure> Failed);
