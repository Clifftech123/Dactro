namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="TransferUtilityUploadRequest"/> for an upload in parts.
/// </summary>
internal static class TransferUtilityUploadRequestMapper
{
    internal static TransferUtilityUploadRequest ToTransferUtilityUploadRequest(string bucketName, string key,
        Stream content, S3UploadOptions options)
    {
        var request = new TransferUtilityUploadRequest
        {
            BucketName = bucketName,
            Key = key,
            InputStream = content,
            PartSize = ChoosePartSize(content, options.Transfer.PartSize),
            ContentType = options.ContentType,
            StorageClass = options.StorageClass,
            ServerSideEncryptionMethod = options.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options.KmsKeyId,
            ChecksumAlgorithm = options.ChecksumAlgorithm,
            IfMatch = options.IfMatch,
            // If-None-Match: * makes AWS refuse to complete the upload over an existing key.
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

    // An upload has at most 10,000 parts, so content of known length gets parts large enough to fit, in whole MiB.
    private static long ChoosePartSize(Stream content, long partSize)
    {
        if (!content.CanSeek)
            return partSize;
        const long mebibyte = 1024 * 1024;
        var needed = (content.Length - content.Position + S3ArgumentGuard.MaxParts - 1) / S3ArgumentGuard.MaxParts;
        return Math.Max(partSize, (needed + mebibyte - 1) / mebibyte * mebibyte);
    }
}
