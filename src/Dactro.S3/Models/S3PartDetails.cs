namespace Dactro.S3;

/// <summary>
/// A part stored for an upload in parts.
/// </summary>
/// <param name="PartNumber">
/// The number of the part.
/// </param>
/// <param name="ETag">
/// The entity tag of the part.
/// </param>
/// <param name="Size">
/// The size of the part in bytes.
/// </param>
/// <param name="LastModified">
/// When the part was uploaded.
/// </param>
public sealed record S3PartDetails(int PartNumber, string ETag, long Size, DateTimeOffset? LastModified)
{
    /// <summary>
    /// Gets the checksums of the part, by algorithm name such as <c>SHA256</c>.
    /// </summary>
    public IReadOnlyDictionary<string, string> Checksums { get; init; } = new Dictionary<string, string>();
}
