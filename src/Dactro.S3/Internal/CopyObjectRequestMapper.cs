namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="CopyObjectRequest"/> for a copy, and for a metadata change, which AWS does as a
/// copy of the object onto itself.
/// </summary>
internal static class CopyObjectRequestMapper
{
    internal static CopyObjectRequest ToCopyObjectRequest(string sourceBucketName, string sourceKey,
        string destinationBucketName, string destinationKey, S3CopyOptions options)
    {
        var request = new CopyObjectRequest
        {
            SourceBucket = sourceBucketName,
            SourceKey = sourceKey,
            SourceVersionId = options.SourceVersionId,
            ETagToMatch = options.SourceIfMatch,
            DestinationBucket = destinationBucketName,
            DestinationKey = destinationKey,
            // If-None-Match: * makes AWS refuse to replace an existing destination.
            IfNoneMatch = options.Overwrite ? null : "*",
            StorageClass = options.StorageClass,
            ServerSideEncryptionMethod = options.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options.KmsKeyId,
        };
        if (options.Metadata.Count > 0)
        {
            request.MetadataDirective = S3MetadataDirective.REPLACE;
            request.ContentType = options.ContentType;
            request.Metadata.AddRange(options.Metadata);
        }

        if (options.Tags.Count > 0)
        {
            request.TaggingDirective = TaggingDirective.REPLACE;
            request.TagSet = options.Tags.ToTagSet();
        }

        return request;
    }

    // AWS replaces every content header when metadata is replaced, so the current ones are sent again.
    internal static CopyObjectRequest ToMetadataCopyRequest(string bucketName, string key,
        GetObjectMetadataResponse current, IDictionary<string, string> metadata)
    {
        var request = new CopyObjectRequest
        {
            SourceBucket = bucketName,
            SourceKey = key,
            ETagToMatch = current.ETag,
            DestinationBucket = bucketName,
            DestinationKey = key,
            MetadataDirective = S3MetadataDirective.REPLACE,
            ContentType = current.Headers.ContentType,
            CacheControl = current.Headers.CacheControl,
            ContentDisposition = current.Headers.ContentDisposition,
            ContentEncoding = current.Headers.ContentEncoding,
            ContentLanguage = current.ContentLanguage,
            WebsiteRedirectLocation = current.WebsiteRedirectLocation,
            StorageClass = current.StorageClass,
            ServerSideEncryptionMethod = current.ServerSideEncryptionMethod,
            ServerSideEncryptionKeyManagementServiceKeyId = current.ServerSideEncryptionKeyManagementServiceKeyId,
        };
        request.Metadata.AddRange(metadata);
        return request;
    }
}
