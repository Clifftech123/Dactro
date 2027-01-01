namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="TransferUtilityDownloadRequest"/> for a download to a file.
/// </summary>
internal static class TransferUtilityDownloadRequestMapper
{
    internal static TransferUtilityDownloadRequest ToTransferUtilityDownloadRequest(string bucketName, string key,
        string filePath, string? versionId, string? ifMatch, S3TransferOptions transfer) =>
        new()
        {
            BucketName = bucketName,
            Key = key,
            FilePath = filePath,
            VersionId = versionId,
            IfMatch = ifMatch,
            // Ranges of PartSize, rather than the parts the object was uploaded in, keep memory at
            // MaximumConcurrency times PartSize for every object.
            MultipartDownloadType = MultipartDownloadType.RANGE,
            PartSize = transfer.PartSize,
        };
}
