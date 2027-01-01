namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.CompleteMultipartUploadAsync"/>.
/// </summary>
public sealed class S3CompleteMultipartUploadOptions
{
    /// <summary>
    /// Gets or sets whether an existing object with the same key is replaced. The default is <c>true</c>. When it is
    /// <c>false</c> and the key exists, AWS returns 412 Precondition Failed and the upload stays open.
    /// </summary>
    public bool Overwrite { get; set; } = true;

    /// <summary>
    /// Gets or sets an ETag the existing object must have, so a newer write is never lost. Otherwise AWS returns 412
    /// Precondition Failed.
    /// </summary>
    public string? IfMatch { get; set; }
}
