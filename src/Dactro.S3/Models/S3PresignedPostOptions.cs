namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.GeneratePresignedPostAsync"/>: conditions the upload must meet.
/// </summary>
public sealed class S3PresignedPostOptions
{
    /// <summary>
    /// Gets or sets the media type the upload must have. It is sent as the <c>Content-Type</c> form field.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the fewest bytes the file may have. AWS rejects a smaller file.
    /// </summary>
    public long? MinimumSize { get; set; }

    /// <summary>
    /// Gets or sets the most bytes the file may have. AWS rejects a larger file, which a presigned URL cannot do.
    /// </summary>
    public long? MaximumSize { get; set; }

    /// <summary>
    /// Gets the user-defined metadata the object gets. Each entry is sent as an <c>x-amz-meta-</c> form field.
    /// </summary>
    public IDictionary<string, string> Metadata { get; } = new Dictionary<string, string>();
}
