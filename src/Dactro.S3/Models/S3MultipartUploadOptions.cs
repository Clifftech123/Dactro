namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.StartMultipartUploadAsync"/>: what the object gets when the upload is
/// completed.
/// </summary>
public sealed class S3MultipartUploadOptions
{
    /// <summary>
    /// Gets or sets the media type of the content, such as <c>video/mp4</c>. When it is not set, AWS stores
    /// <c>binary/octet-stream</c>.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the <c>Cache-Control</c> header returned when the object is downloaded.
    /// </summary>
    public string? CacheControl { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Disposition</c> header returned when the object is downloaded.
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
    /// Gets the user-defined metadata stored with the object, up to 2 KB.
    /// </summary>
    public IDictionary<string, string> Metadata { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets the tags of the object: up to 10, keys up to 128 characters and values up to 256.
    /// </summary>
    public IDictionary<string, string> Tags { get; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or sets the storage class of the object. When it is not set, the bucket's default is used.
    /// </summary>
    public S3StorageClass? StorageClass { get; set; }

    /// <summary>
    /// Gets or sets the server-side encryption of the object. When it is not set, the bucket's default is used.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; set; }

    /// <summary>
    /// Gets or sets the AWS KMS key that encrypts the object, when <see cref="ServerSideEncryption"/> uses AWS KMS.
    /// </summary>
    public string? KmsKeyId { get; set; }

    /// <summary>
    /// Gets or sets the checksum algorithm of every part. AWS checks each part, and the object keeps a checksum
    /// built from them.
    /// </summary>
    public ChecksumAlgorithm? ChecksumAlgorithm { get; set; }
}
