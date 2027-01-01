namespace Dactro.S3.Internal;

/// <summary>
/// Turns what the AWS SDK returns for an upload in parts into an <see cref="S3MultipartUpload"/>.
/// </summary>
internal static class S3MultipartUploadMapper
{
    internal static S3MultipartUpload ToS3MultipartUpload(string bucketName, string key,
        InitiateMultipartUploadResponse response, ChecksumAlgorithm? checksumAlgorithm) =>
        new(bucketName, key, response.UploadId) { ChecksumAlgorithm = checksumAlgorithm };

    internal static S3MultipartUpload ToS3MultipartUpload(string bucketName, MultipartUpload upload) =>
        new(bucketName, upload.Key, upload.UploadId)
        {
            ChecksumAlgorithm = upload.ChecksumAlgorithm,
            Initiated = upload.Initiated.ToUtcDateTimeOffset(),
            StorageClass = upload.StorageClass,
        };
}
