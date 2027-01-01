namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.UploadAsync"/>.
/// </summary>
public sealed class S3UploadOptions
{
    /// <summary>
    /// Gets or sets the media type of the content, such as <c>application/pdf</c>. When it is not set, AWS stores
    /// <c>binary/octet-stream</c>.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the <c>Cache-Control</c> header returned when the object is downloaded.
    /// </summary>
    public string? CacheControl { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Disposition</c> header returned when the object is downloaded, such as
    /// <c>attachment; filename="report.pdf"</c>.
    /// </summary>
    public string? ContentDisposition { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Encoding</c> of the content, such as <c>gzip</c>.
    /// </summary>
    public string? ContentEncoding { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Language</c> of the content, such as <c>en-GB</c>.
    /// </summary>
    public string? ContentLanguage { get; set; }

    /// <summary>
    /// Gets the user-defined metadata stored with the object. AWS allows up to 2 KB of metadata, counted as the
    /// UTF-8 bytes of every name and value, and returns 400 when it is larger.
    /// </summary>
    public IDictionary<string, string> Metadata { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets the tags stored with the object: up to 10, with names up to 128 characters and values up to 256.
    /// </summary>
    public IDictionary<string, string> Tags { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or sets the <see cref="S3StorageClass"/>, such as <see cref="S3StorageClass.StandardInfrequentAccess"/>.
    /// When it is not set, AWS uses <see cref="S3StorageClass.Standard"/>.
    /// </summary>
    public S3StorageClass? StorageClass { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="ServerSideEncryptionMethod"/>. When it is not set, AWS encrypts the object with
    /// the bucket's default, which is SSE-S3 unless the bucket says otherwise.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; set; }

    /// <summary>
    /// Gets or sets the ID or ARN of the AWS KMS key, used with <see cref="ServerSideEncryptionMethod.AWSKMS"/>.
    /// </summary>
    public string? KmsKeyId { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="Amazon.S3.ChecksumAlgorithm"/> AWS uses to check the upload. When it is not set,
    /// the AWS SDK sends a CRC64NVME checksum.
    /// </summary>
    public ChecksumAlgorithm? ChecksumAlgorithm { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an object with the same key is replaced. The default is
    /// <c>true</c>. When it is <c>false</c> and the key exists, AWS returns 412 Precondition Failed.
    /// </summary>
    public bool Overwrite { get; set; } = true;

    /// <summary>
    /// Gets or sets an ETag the existing object must have. When the object has changed, AWS returns 412
    /// Precondition Failed, so a newer write is never lost.
    /// </summary>
    public string? IfMatch { get; set; }

    /// <summary>
    /// Gets the <see cref="S3TransferOptions"/> that decide when content is uploaded in parts, and how.
    /// </summary>
    public S3TransferOptions Transfer { get; } = new();
}
