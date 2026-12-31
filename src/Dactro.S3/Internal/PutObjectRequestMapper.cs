namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="PutObjectRequest"/> for an upload.
/// </summary>
internal static class PutObjectRequestMapper
{
    internal static PutObjectRequest ToPutObjectRequest(string bucketName, string key, Stream content,
        S3UploadOptions options)
    {
        var request = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = key,
            InputStream = content,
            ContentType = options.ContentType,
            StorageClass = options.StorageClass,
            ServerSideEncryptionMethod = options.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options.KmsKeyId,
            ChecksumAlgorithm = options.ChecksumAlgorithm,
            IfMatch = options.IfMatch,
            // If-None-Match: * makes AWS refuse to replace an existing key.
            IfNoneMatch = options.Overwrite ? null : "*",
            // The caller owns the stream, so it is neither closed nor rewound.
            AutoCloseStream = false,
            AutoResetStreamPosition = false,
        };
        if (options.CacheControl is not null)
            request.Headers.CacheControl = options.CacheControl;
        if (options.ContentDisposition is not null)
            request.Headers.ContentDisposition = options.ContentDisposition;
        if (options.ContentEncoding is not null)
            request.Headers.ContentEncoding = options.ContentEncoding;
        if (options.ContentLanguage is not null)
            request.Headers.ContentLanguage = options.ContentLanguage;
        request.Metadata.AddRange(options.Metadata);
        if (options.Tags.Count > 0)
            request.TagSet = options.Tags.ToTagSet();
        return request;
    }
}
