namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="TransferUtilityConfig"/> from <see cref="S3TransferOptions"/>.
/// </summary>
internal static class TransferUtilityConfigMapper
{
    internal static TransferUtilityConfig ToTransferUtilityConfig(S3TransferOptions transfer) =>
        new()
        {
            MinSizeBeforePartUpload = transfer.MultipartThreshold,
            ConcurrentServiceRequests = transfer.MaximumConcurrency,
        };
}
