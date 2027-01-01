namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="GetPreSignedUrlRequest"/> for downloads, uploads and parts of uploads.
/// </summary>
internal static class GetPreSignedUrlRequestMapper
{
    internal static GetPreSignedUrlRequest ToDownloadRequest(string bucketName, string key, TimeSpan expiresIn,
        S3DownloadUrlOptions? options)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = key,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(expiresIn),
            VersionId = options?.VersionId,
        };
        // These become response-* query parameters, signed into the URL, that set the headers of the download.
        request.ResponseHeaderOverrides.ContentType = options?.ContentType;
        request.ResponseHeaderOverrides.ContentDisposition = options?.ContentDisposition;
        request.ResponseHeaderOverrides.CacheControl = options?.CacheControl;
        request.ResponseHeaderOverrides.ContentEncoding = options?.ContentEncoding;
        request.ResponseHeaderOverrides.ContentLanguage = options?.ContentLanguage;
        return request;
    }

    internal static GetPreSignedUrlRequest ToUploadRequest(string bucketName, string key, TimeSpan expiresIn,
        S3UploadUrlOptions? options) =>
        new()
        {
            BucketName = bucketName,
            Key = key,
            Verb = HttpVerb.PUT,
            Expires = DateTime.UtcNow.Add(expiresIn),
            ContentType = options?.ContentType,
            ServerSideEncryptionMethod = options?.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options?.KmsKeyId,
        };

    internal static GetPreSignedUrlRequest ToGetPreSignedUrlRequest(S3MultipartUpload upload, int partNumber,
        TimeSpan expiresIn) =>
        new()
        {
            BucketName = upload.BucketName,
            Key = upload.Key,
            UploadId = upload.UploadId,
            PartNumber = partNumber,
            Verb = HttpVerb.PUT,
            Expires = DateTime.UtcNow.Add(expiresIn),
        };
}
