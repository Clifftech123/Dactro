namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.DeleteAsync"/>.
/// </summary>
public sealed class S3DeleteOptions
{
    /// <summary>
    /// Gets or sets the version to delete permanently. When it is not set, a versioned bucket keeps the earlier
    /// versions and adds a delete marker. Needs the <c>s3:DeleteObjectVersion</c> permission.
    /// </summary>
    public string? VersionId { get; set; }

    /// <summary>
    /// Gets or sets an ETag the object must have. Otherwise AWS returns 412 Precondition Failed and keeps the
    /// object.
    /// </summary>
    public string? IfMatch { get; set; }
}
