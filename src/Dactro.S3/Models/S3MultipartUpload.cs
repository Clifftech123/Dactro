namespace Dactro.S3;

/// <summary>
/// An upload in parts that has started and is not yet completed or aborted.
/// </summary>
/// <remarks>
/// Keep the bucket name, key and upload ID to continue the upload later, even from another process: create the
/// record again from them, with the same <see cref="ChecksumAlgorithm"/>.
/// </remarks>
/// <param name="BucketName">
/// The name of the bucket.
/// </param>
/// <param name="Key">
/// The key the object gets when the upload is completed.
/// </param>
/// <param name="UploadId">
/// The ID AWS gave the upload.
/// </param>
public sealed record S3MultipartUpload(string BucketName, string Key, string UploadId)
{
    /// <summary>
    /// Gets the checksum algorithm the upload was started with, which every part must use, or <c>null</c> for the
    /// AWS SDK's default.
    /// </summary>
    public ChecksumAlgorithm? ChecksumAlgorithm { get; init; }

    /// <summary>
    /// Gets when the upload started. It is set for uploads returned by
    /// <see cref="IS3StorageClient.GetMultipartUploadsAsync"/>.
    /// </summary>
    public DateTimeOffset? Initiated { get; init; }

    /// <summary>
    /// Gets the storage class the object gets. It is set for uploads returned by
    /// <see cref="IS3StorageClient.GetMultipartUploadsAsync"/>.
    /// </summary>
    public S3StorageClass? StorageClass { get; init; }
}
