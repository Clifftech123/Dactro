namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Chooses how long to wait before a batch's unprocessed items are sent again.
/// </summary>
/// <remarks>
/// AWS recommends exponential backoff for unprocessed items (Amazon DynamoDB API Reference, "BatchWriteItem").
/// The wait is random up to a limit that doubles on each attempt ("full jitter", AWS Architecture Blog,
/// "Exponential Backoff And Jitter"), so clients that were throttled together do not all retry together. The limit
/// stops at 20 seconds, the longest wait of the AWS SDK's standard retry mode.
/// </remarks>
internal static class BatchWriteBackoff
{
    internal static readonly TimeSpan BaseDelay = TimeSpan.FromMilliseconds(50);
    internal static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(20);

    internal static TimeSpan GetDelay(int attempt, Random random)
    {
        var limit = Math.Min(MaxDelay.TotalMilliseconds, BaseDelay.TotalMilliseconds * Math.Pow(2, attempt));
        return TimeSpan.FromMilliseconds(random.NextDouble() * limit);
    }
}
