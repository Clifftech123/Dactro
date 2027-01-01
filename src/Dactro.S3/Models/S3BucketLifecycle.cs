namespace Dactro.S3;

/// <summary>
/// The lifecycle rules of a bucket: when objects move to another storage class and when they expire.
/// </summary>
/// <param name="Rules">
/// The rules, 1 to 1,000.
/// </param>
public sealed record S3BucketLifecycle(IReadOnlyList<LifecycleRule> Rules)
{
    /// <summary>
    /// Gets the smallest object size that a transition rule moves. The AWS default is
    /// <see cref="TransitionDefaultMinimumObjectSize.AllStorageClasses128K"/>: objects under 128 KB stay where they
    /// are.
    /// </summary>
    public TransitionDefaultMinimumObjectSize? TransitionDefaultMinimumObjectSize { get; init; }
}
