namespace Dactro.S3;

/// <summary>
/// How a large object is split into parts that move in parallel.
/// </summary>
/// <remarks>
/// AWS recommends multipart upload for objects of 100 MB or more. A part is 5 MiB to 5 GiB, and an upload has at most
/// 10,000 parts, so the part size sets the largest object one upload can send: 8 MiB parts reach about 78 GiB. For a
/// stream of known length a larger part size is chosen when needed; for a stream of unknown length, set
/// <see cref="PartSize"/> for the largest content you expect.
/// </remarks>
public sealed class S3TransferOptions
{
    /// <summary>
    /// The smallest part AWS accepts, 5 MiB.
    /// </summary>
    public const long MinimumPartSize = 5L * 1024 * 1024;

    /// <summary>
    /// The largest part AWS accepts, 5 GiB.
    /// </summary>
    public const long MaximumPartSize = 5L * 1024 * 1024 * 1024;

    /// <summary>
    /// Gets or sets the size from which content moves in parts. Smaller content moves in one request. The default is
    /// 16 MiB, the AWS SDK's own default.
    /// </summary>
    public long MultipartThreshold { get; set; } = 16L * 1024 * 1024;

    /// <summary>
    /// Gets or sets the size of each part, from <see cref="MinimumPartSize"/> to <see cref="MaximumPartSize"/>. The
    /// default is 8 MiB.
    /// </summary>
    public long PartSize { get; set; } = 8L * 1024 * 1024;

    /// <summary>
    /// Gets or sets how many parts move at the same time. Each part in flight is held in memory. The default is 4.
    /// </summary>
    public int MaximumConcurrency { get; set; } = 4;
}
