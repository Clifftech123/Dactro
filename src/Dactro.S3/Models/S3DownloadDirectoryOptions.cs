namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.DownloadDirectoryAsync"/>.
/// </summary>
public sealed class S3DownloadDirectoryOptions
{
    /// <summary>
    /// Gets the <see cref="S3TransferOptions"/> for each object. Objects also download in parallel.
    /// </summary>
    public S3TransferOptions Transfer { get; } = new();
}
