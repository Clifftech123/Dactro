namespace Dactro.S3.Internal;

/// <summary>
/// Turns what the AWS SDK returns for a copy, in one request or in parts, into an <see cref="S3CopyResult"/>.
/// </summary>
internal static class S3CopyResultMapper
{
    internal static S3CopyResult ToS3CopyResult(CopyObjectResponse response) =>
        new(response.ETag, response.VersionId, response.SourceVersionId);

    internal static S3CopyResult ToS3CopyResult(CompleteMultipartUploadResponse response, string? sourceVersionId) =>
        new(response.ETag, response.VersionId, sourceVersionId);
}
