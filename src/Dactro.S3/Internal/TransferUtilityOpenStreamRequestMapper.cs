namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="TransferUtilityOpenStreamRequest"/> for a parallel download to a stream.
/// </summary>
internal static class TransferUtilityOpenStreamRequestMapper
{
    internal static TransferUtilityOpenStreamRequest ToTransferUtilityOpenStreamRequest(string bucketName, string key,
        S3OpenReadOptions options) =>
        new()
        {
            BucketName = bucketName,
            Key = key,
            VersionId = options.VersionId,
            IfMatch = options.IfMatch,
            // Ranges of PartSize keep memory at MaximumConcurrency times PartSize.
            MultipartDownloadType = MultipartDownloadType.RANGE,
            PartSize = options.Transfer.PartSize,
            MaxInMemoryParts = options.Transfer.MaximumConcurrency,
        };
}
