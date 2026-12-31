using Amazon.Runtime;

namespace Dactro;

/// <summary>
/// How the AWS clients retry requests that fail for a reason that may pass, such as throttling or a
/// network error.
/// </summary>
/// <remarks>
/// A setting left empty keeps the AWS SDK default.
/// </remarks>
public sealed class DactroRetryOptions
{
    /// <summary>
    /// The largest value <see cref="MaxErrorRetry"/> accepts.
    /// </summary>
    public const int MaxErrorRetryLimit = 10;

    /// <summary>
    /// Gets or sets the number of times a failed request is retried, from <c>0</c> to
    /// <see cref="MaxErrorRetryLimit"/>. <c>0</c> turns retries off.
    /// </summary>
    public int? MaxErrorRetry { get; set; }

    /// <summary>
    /// Gets or sets the <see cref="RequestRetryMode"/> that decides when to retry and how long to wait.
    /// </summary>
    public RequestRetryMode? Mode { get; set; }
}
