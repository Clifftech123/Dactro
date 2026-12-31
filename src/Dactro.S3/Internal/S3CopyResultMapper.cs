namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="CopyObjectResponse"/> into an <see cref="S3CopyResult"/>.
/// </summary>
internal static class S3CopyResultMapper
{
    internal static S3CopyResult ToS3CopyResult(CopyObjectResponse response) =>
        new(response.ETag, response.VersionId, response.SourceVersionId);
}
