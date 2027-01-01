namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.CopyAsync"/> and <see cref="IS3StorageClient.MoveAsync"/>.
/// </summary>
public sealed class S3CopyOptions
{
    /// <summary>
    /// Gets or sets the version of the source to copy. When it is not set, the current version is copied.
    /// </summary>
    public string? SourceVersionId { get; set; }

    /// <summary>
    /// Gets or sets an ETag the source must have. Otherwise AWS returns 412 Precondition Failed.
    /// </summary>
    public string? SourceIfMatch { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an object at the destination is replaced. The default is
    /// <c>true</c>. When it is <c>false</c> and the destination exists, AWS returns 412 Precondition Failed.
    /// </summary>
    public bool Overwrite { get; set; } = true;

    /// <summary>
    /// Gets the user-defined metadata for the copy. When it is empty, the source's metadata and content headers
    /// are copied. When it has entries, they replace the source's metadata, and the content headers below are
    /// used instead of the source's.
    /// </summary>
    public IDictionary<string, string> Metadata { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or sets the media type of the copy, used when <see cref="Metadata"/> has entries.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets the tags for the copy. When it is empty, the source's tags are copied. When it has entries, they
    /// replace them.
    /// </summary>
    public IDictionary<string, string> Tags { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or sets the <see cref="S3StorageClass"/> of the copy. When it is not set, AWS uses
    /// <see cref="S3StorageClass.Standard"/>.
    /// </summary>
    public S3StorageClass? StorageClass { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="ServerSideEncryptionMethod"/> of the copy. When it is not set, AWS uses the
    /// destination bucket's default.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; set; }

    /// <summary>
    /// Gets or sets the ID or ARN of the AWS KMS key, used with <see cref="ServerSideEncryptionMethod.AWSKMS"/>.
    /// </summary>
    public string? KmsKeyId { get; set; }

    /// <summary>
    /// Gets the <see cref="S3TransferOptions"/> for a source larger than one copy request takes. A source up to
    /// <see cref="S3TransferOptions.MultipartThreshold"/>, 5 GiB by default, is copied in one request; a larger one
    /// is copied in parts of at least <see cref="S3TransferOptions.PartSize"/>, 512 MiB by default, inside AWS.
    /// </summary>
    public S3TransferOptions Transfer { get; } = new()
    {
        MultipartThreshold = S3TransferOptions.MaximumPartSize,
        PartSize = 512L * 1024 * 1024,
    };
}
