namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.CopyPartAsync"/>.
/// </summary>
public sealed class S3CopyPartOptions
{
    /// <summary>
    /// Gets or sets the bytes of the source to copy. When it is not set, the whole source is copied, which must then
    /// be 5 GiB or less.
    /// </summary>
    public S3ByteRange? Range { get; set; }

    /// <summary>
    /// Gets or sets the version of the source to copy. When it is not set, the current version is copied.
    /// </summary>
    public string? SourceVersionId { get; set; }

    /// <summary>
    /// Gets or sets an ETag the source must have, so every part comes from the same content. Otherwise AWS returns
    /// 412 Precondition Failed.
    /// </summary>
    public string? SourceIfMatch { get; set; }
}
