namespace Dactro.S3;

/// <summary>
/// A part that was uploaded, as <see cref="IS3StorageClient.CompleteMultipartUploadAsync"/> needs it.
/// </summary>
/// <remarks>
/// For a part a browser uploaded with a presigned URL, create it from the part number and the <c>ETag</c> header
/// AWS returned.
/// </remarks>
/// <param name="PartNumber">
/// The number of the part, from 1 to 10,000. Parts are joined in this order.
/// </param>
/// <param name="ETag">
/// The entity tag AWS returned for the part.
/// </param>
public sealed record S3UploadedPart(int PartNumber, string ETag)
{
    /// <summary>
    /// Gets the checksums AWS returned for the part, by algorithm name such as <c>SHA256</c>. Uploads started with a
    /// checksum algorithm need them to complete.
    /// </summary>
    public IReadOnlyDictionary<string, string> Checksums { get; init; } = new Dictionary<string, string>();
}
