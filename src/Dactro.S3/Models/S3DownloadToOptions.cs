namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.DownloadToAsync"/>.
/// </summary>
public sealed class S3DownloadToOptions
{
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
    /// Gets the <see cref="S3TransferOptions"/> that split a large object into parts downloaded in parallel.
    /// </summary>
    public S3TransferOptions Transfer { get; } = new();
}
