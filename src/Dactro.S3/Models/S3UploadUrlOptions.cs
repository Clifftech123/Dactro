namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.GenerateUploadUrlAsync"/>. Each one is signed into the URL, so the client
/// must send the matching header or AWS returns 403.
/// </summary>
public sealed class S3UploadUrlOptions
{
    /// <summary>
    /// Gets or sets the media type the upload must have. The client sends it as the <c>Content-Type</c> header.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the server-side encryption of the object. The client sends it as the
    /// <c>x-amz-server-side-encryption</c> header.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; set; }

    /// <summary>
    /// Gets or sets the AWS KMS key that encrypts the object. The client sends it as the
    /// <c>x-amz-server-side-encryption-aws-kms-key-id</c> header.
    /// </summary>
    public string? KmsKeyId { get; set; }
}
