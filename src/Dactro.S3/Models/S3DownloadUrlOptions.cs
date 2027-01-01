namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.GenerateDownloadUrlAsync"/>.
/// </summary>
public sealed class S3DownloadUrlOptions
{
    /// <summary>
    /// Gets or sets the version the URL downloads. When it is not set, the current version is downloaded.
    /// </summary>
    public string? VersionId { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Type</c> header the download returns, in place of the stored one.
    /// </summary>
    public string? ContentType { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Disposition</c> header the download returns, such as
    /// <c>attachment; filename="report.pdf"</c>, so a browser saves the file under that name.
    /// </summary>
    public string? ContentDisposition { get; set; }

    /// <summary>
    /// Gets or sets the <c>Cache-Control</c> header the download returns, in place of the stored one.
    /// </summary>
    public string? CacheControl { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Encoding</c> header the download returns, in place of the stored one.
    /// </summary>
    public string? ContentEncoding { get; set; }

    /// <summary>
    /// Gets or sets the <c>Content-Language</c> header the download returns, in place of the stored one.
    /// </summary>
    public string? ContentLanguage { get; set; }
}
