namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.RenameAsync"/>.
/// </summary>
public sealed class S3RenameOptions
{
    /// <summary>
    /// Gets or sets whether an object with the new name is replaced. The default is <c>true</c>. When it is
    /// <c>false</c> and the name is taken, AWS returns 412 Precondition Failed.
    /// </summary>
    public bool Overwrite { get; set; } = true;

    /// <summary>
    /// Gets or sets an ETag the object with the new name must have to be replaced. Otherwise AWS returns 412
    /// Precondition Failed.
    /// </summary>
    public string? DestinationIfMatch { get; set; }

    /// <summary>
    /// Gets or sets an ETag the object being renamed must have. Otherwise AWS returns 412 Precondition Failed.
    /// </summary>
    public string? SourceIfMatch { get; set; }
}
