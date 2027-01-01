namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="UploadPartRequest"/> for one part.
/// </summary>
internal static class UploadPartRequestMapper
{
    internal static UploadPartRequest ToUploadPartRequest(S3MultipartUpload upload, int partNumber, Stream content) =>
        new()
        {
            BucketName = upload.BucketName,
            Key = upload.Key,
            UploadId = upload.UploadId,
            PartNumber = partNumber,
            InputStream = content,
            // Every part uses the algorithm the upload was started with, or AWS rejects it.
            ChecksumAlgorithm = upload.ChecksumAlgorithm,
        };
}
