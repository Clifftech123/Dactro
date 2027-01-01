namespace Dactro.S3.Internal;

/// <summary>
/// Builds the AWS SDK's <see cref="TransferUtilityUploadDirectoryRequest"/> for a directory upload.
/// </summary>
internal static class TransferUtilityUploadDirectoryRequestMapper
{
    internal static TransferUtilityUploadDirectoryRequest ToTransferUtilityUploadDirectoryRequest(string bucketName,
        string directoryPath, S3UploadDirectoryOptions options) =>
        new()
        {
            BucketName = bucketName,
            Directory = directoryPath,
            KeyPrefix = options.KeyPrefix,
            SearchPattern = options.SearchPattern,
            SearchOption = options.Recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly,
            StorageClass = options.StorageClass,
            ServerSideEncryptionMethod = options.ServerSideEncryption,
            ServerSideEncryptionKeyManagementServiceKeyId = options.KmsKeyId,
            UploadFilesConcurrently = true,
        };
}
