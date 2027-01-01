namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="CopyPartRequest"/> that copies bytes of an object as one part.
/// </summary>
internal static class CopyPartRequestMapper
{
    internal static CopyPartRequest ToCopyPartRequest(S3MultipartUpload upload, int partNumber,
        string sourceBucketName, string sourceKey, S3CopyPartOptions? options)
    {
        var request = new CopyPartRequest
        {
            SourceBucket = sourceBucketName,
            SourceKey = sourceKey,
            SourceVersionId = options?.SourceVersionId,
            DestinationBucket = upload.BucketName,
            DestinationKey = upload.Key,
            UploadId = upload.UploadId,
            PartNumber = partNumber,
        };
        if (options?.Range is { } range)
        {
            request.FirstByte = range.Start;
            request.LastByte = range.End;
        }
        if (options?.SourceIfMatch is { } etag)
            request.ETagToMatch = [etag];
        return request;
    }
}
