namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="InitiateMultipartUploadRequest"/> that starts an upload in parts, for new content
/// or for a copy in parts.
/// </summary>
internal static class InitiateMultipartUploadRequestMapper
{
    internal static InitiateMultipartUploadRequest ToInitiateMultipartUploadRequest(string bucketName, string key,
        S3MultipartUploadOptions options)
    {
        var request = new InitiateMultipartUploadRequest
        {
            BucketName = bucketName,
            Key = key,
            ContentType = options.ContentType,
            StorageClass = options.StorageClass,
            ServerSideEncryptionMethod = options.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options.KmsKeyId,
            ChecksumAlgorithm = options.ChecksumAlgorithm,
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

    // A copy in parts gets what a single CopyObject would give it: the source's content headers and metadata, or the
    // replacements the caller set, and the tags passed in.
    internal static InitiateMultipartUploadRequest ToCopyInitiateMultipartUploadRequest(string bucketName, string key,
        GetObjectMetadataResponse source, IDictionary<string, string> metadata, string? contentType,
        IDictionary<string, string> tags, S3StorageClass? storageClass, ServerSideEncryptionMethod? encryption,
        string? kmsKeyId)
    {
        var replace = metadata.Count > 0;
        var request = new InitiateMultipartUploadRequest
        {
            BucketName = bucketName,
            Key = key,
            ContentType = replace ? contentType : source.Headers.ContentType,
            StorageClass = storageClass,
            ServerSideEncryptionMethod = encryption,
            ServerSideEncryptionKeyManagementServiceKeyId = kmsKeyId,
            WebsiteRedirectLocation = replace ? null : source.WebsiteRedirectLocation,
        };
        if (!replace)
        {
            request.Headers.CacheControl = source.Headers.CacheControl;
            request.Headers.ContentDisposition = source.Headers.ContentDisposition;
            request.Headers.ContentEncoding = source.Headers.ContentEncoding;
            request.Headers.ContentLanguage = source.ContentLanguage;
        }
        if (replace)
            request.Metadata.AddRange(metadata);
        else
            foreach (var (name, value) in source.Metadata.ToReadOnlyDictionary())
                request.Metadata.Add(name, value);
        if (tags.Count > 0)
            request.TagSet = tags.ToTagSet();
        return request;
    }
}
