namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.UploadDirectoryAsync"/>.
/// </summary>
public sealed class S3UploadDirectoryOptions
{
    /// <summary>
    /// Gets or sets the prefix put before each file's relative path to make its key, such as <c>backups/2026/</c>.
    /// When it is not set, the relative path is the key.
    /// </summary>
    public string? KeyPrefix { get; set; }

    /// <summary>
    /// Gets or sets the pattern files must match, such as <c>*.pdf</c>. The default is <c>*</c>, every file.
    /// </summary>
    public string SearchPattern { get; set; } = "*";

    /// <summary>
    /// Gets or sets whether files in subdirectories are uploaded too. The default is <c>true</c>.
    /// </summary>
    public bool Recursive { get; set; } = true;

    /// <summary>
    /// Gets or sets the storage class of the objects. When it is not set, the bucket's default is used.
    /// </summary>
    public S3StorageClass? StorageClass { get; set; }

    /// <summary>
    /// Gets or sets the server-side encryption of the objects. When it is not set, the bucket's default is used.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; set; }

    /// <summary>
    /// Gets or sets the AWS KMS key that encrypts the objects, when <see cref="ServerSideEncryption"/> uses AWS KMS.
    /// </summary>
    public string? KmsKeyId { get; set; }

    /// <summary>
    /// Gets the <see cref="S3TransferOptions"/> for each file. Files also upload in parallel.
    /// </summary>
    public S3TransferOptions Transfer { get; } = new();
}
