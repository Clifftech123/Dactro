namespace Dactro.S3;

/// <summary>
/// A bucket in a list of buckets.
/// </summary>
/// <param name="Name">
/// The name of the bucket.
/// </param>
/// <param name="CreationDate">
/// When the bucket was created.
/// </param>
/// <param name="Region">
/// The AWS Region of the bucket.
/// </param>
/// <param name="Arn">
/// The Amazon Resource Name of the bucket.
/// </param>
public sealed record S3BucketDetails(string Name, DateTimeOffset? CreationDate, string? Region, string? Arn);
