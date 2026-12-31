namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="PutObjectResponse"/> into an <see cref="S3UploadResult"/>.
/// </summary>
internal static class S3UploadResultMapper
{
    internal static S3UploadResult ToS3UploadResult(PutObjectResponse response) =>
        new(response.ETag, response.VersionId);
}
