namespace Dactro.S3;

/// <summary>
/// The properties and metadata of an object, read without downloading it.
/// </summary>
public sealed class S3ObjectProperties
{
    /// <summary>
    /// Gets the size of the object in bytes.
    /// </summary>
    public long ContentLength { get; init; }

    /// <summary>
    /// Gets the media type of the object, such as <c>application/pdf</c>.
    /// </summary>
    public string? ContentType { get; init; }

    /// <summary>
    /// Gets the <c>Cache-Control</c> header stored with the object.
    /// </summary>
    public string? CacheControl { get; init; }

    /// <summary>
    /// Gets the <c>Content-Disposition</c> header stored with the object.
    /// </summary>
    public string? ContentDisposition { get; init; }

    /// <summary>
    /// Gets the <c>Content-Encoding</c> header stored with the object.
    /// </summary>
    public string? ContentEncoding { get; init; }

    /// <summary>
    /// Gets the <c>Content-Language</c> header stored with the object.
    /// </summary>
    public string? ContentLanguage { get; init; }

    /// <summary>
    /// Gets the entity tag of the object, which changes when its content changes.
    /// </summary>
    public string? ETag { get; init; }

    /// <summary>
    /// Gets when the object was last written, or <c>null</c> when AWS did not return it.
    /// </summary>
    public DateTimeOffset? LastModified { get; init; }

    /// <summary>
    /// Gets the version ID of the object, or <c>null</c> when the bucket has no versioning.
    /// </summary>
    public string? VersionId { get; init; }

    /// <summary>
    /// Gets the <see cref="S3StorageClass"/> of the object. AWS leaves it out for <c>STANDARD</c>.
    /// </summary>
    public S3StorageClass? StorageClass { get; init; }

    /// <summary>
    /// Gets the <see cref="ServerSideEncryptionMethod"/> the object is encrypted with.
    /// </summary>
    public ServerSideEncryptionMethod? ServerSideEncryption { get; init; }

    /// <summary>
    /// Gets the ID of the AWS KMS key the object is encrypted with, when it uses SSE-KMS.
    /// </summary>
    public string? KmsKeyId { get; init; }

    /// <summary>
    /// Gets the number of tags on the object.
    /// </summary>
    public int TagCount { get; init; }

    /// <summary>
    /// Gets the number of parts, when the object was uploaded in parts and AWS returned it.
    /// </summary>
    public int? PartsCount { get; init; }

    /// <summary>
    /// Gets a value indicating whether a restore from an archive storage class is still running.
    /// </summary>
    public bool? RestoreInProgress { get; init; }

    /// <summary>
    /// Gets when the restored copy of an archived object will be removed.
    /// </summary>
    public DateTimeOffset? RestoreExpiration { get; init; }

    /// <summary>
    /// Gets the user-defined metadata stored with the object, without the <c>x-amz-meta-</c> prefix.
    /// </summary>
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}
