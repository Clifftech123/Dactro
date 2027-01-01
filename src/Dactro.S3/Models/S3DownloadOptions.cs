namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.DownloadAsync"/>.
/// </summary>
public sealed class S3DownloadOptions
{
    /// <summary>
    /// Gets or sets the <see cref="S3ByteRange"/> to download. When it is not set, the whole object is downloaded.
    /// </summary>
    public S3ByteRange? Range { get; set; }

    /// <summary>
    /// Gets or sets the part to download, from 1 to 10,000, of an object uploaded in parts. Set it or
    /// <see cref="Range"/>, not both.
    /// </summary>
    public int? PartNumber { get; set; }

    /// <summary>
    /// Gets or sets the version to download. When it is not set, the current version is downloaded. Needs the
    /// <c>s3:GetObjectVersion</c> permission.
    /// </summary>
    public string? VersionId { get; set; }

    /// <summary>
    /// Gets or sets an ETag the object must have. Otherwise AWS returns 412 Precondition Failed.
    /// </summary>
    public string? IfMatch { get; set; }

    /// <summary>
    /// Gets or sets an ETag the object must not have. When it matches, AWS returns 304 Not Modified.
    /// </summary>
    public string? IfNoneMatch { get; set; }

    /// <summary>
    /// Gets or sets a time the object must have changed after. Otherwise AWS returns 304 Not Modified.
    /// </summary>
    public DateTimeOffset? IfModifiedSince { get; set; }

    /// <summary>
    /// Gets or sets a time the object must not have changed after. Otherwise AWS returns 412 Precondition Failed.
    /// </summary>
    public DateTimeOffset? IfUnmodifiedSince { get; set; }
}
