namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="GetObjectMetadataResponse"/> into <see cref="S3ObjectProperties"/>.
/// </summary>
internal static class S3ObjectPropertiesMapper
{
    internal static S3ObjectProperties ToS3ObjectProperties(GetObjectMetadataResponse response) =>
        new()
        {
            ContentLength = response.ContentLength,
            ContentType = response.Headers.ContentType,
            CacheControl = response.Headers.CacheControl,
            ContentDisposition = response.Headers.ContentDisposition,
            ContentEncoding = response.Headers.ContentEncoding,
            ContentLanguage = response.ContentLanguage,
            ETag = response.ETag,
            LastModified = response.LastModified.ToUtcDateTimeOffset(),
            VersionId = response.VersionId,
            StorageClass = response.StorageClass,
            ServerSideEncryption = response.ServerSideEncryptionMethod,
            KmsKeyId = response.ServerSideEncryptionKeyManagementServiceKeyId,
            TagCount = response.TagsCount ?? 0,
            PartsCount = response.PartsCount,
            RestoreInProgress = response.RestoreInProgress,
            RestoreExpiration = response.RestoreExpiration.ToUtcDateTimeOffset(),
            Metadata = response.Metadata.ToReadOnlyDictionary(),
        };
}
