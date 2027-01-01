namespace Dactro.S3.Internal;

/// <summary>
/// Turns what the AWS SDK returns for an upload into an <see cref="S3UploadResult"/>.
/// </summary>
internal static class S3UploadResultMapper
{
    internal static S3UploadResult ToS3UploadResult(PutObjectResponse response) =>
        new(response.ETag, response.VersionId);

    internal static S3UploadResult ToS3UploadResult(TransferUtilityUploadResponse response) =>
        new(response.ETag, response.VersionId);

    internal static S3UploadResult ToS3UploadResult(CompleteMultipartUploadResponse response) =>
        new(response.ETag, response.VersionId);
}
