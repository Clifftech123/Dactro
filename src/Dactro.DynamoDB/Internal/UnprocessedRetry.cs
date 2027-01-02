namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Sends the requests a batch left unprocessed again, waiting a little longer before each attempt.
/// </summary>
/// <remarks>
/// AWS recommends exponential backoff for unprocessed items and keys (Amazon DynamoDB API Reference,
/// "BatchWriteItem" and "BatchGetItem"). The wait is random up to a limit that doubles on each attempt ("full
/// jitter", AWS Architecture Blog, "Exponential Backoff And Jitter"), so clients that were throttled together do not
/// all retry together. The limit stops at 20 seconds, the longest wait of the AWS SDK's standard retry mode.
/// </remarks>
internal static class UnprocessedRetry
{
    internal static readonly TimeSpan BaseDelay = TimeSpan.FromMilliseconds(50);
    internal static readonly TimeSpan MaxDelay = TimeSpan.FromSeconds(20);

    // Used when the SDK client has no config, as a test double may not. The AWS SDK's standard mode makes 3 attempts.
    private const int DefaultRetries = 2;

    internal static int GetRetries(IAmazonDynamoDB client) =>
        Math.Max(0, client.Config?.MaxErrorRetry ?? DefaultRetries);

    /// <summary>
    /// Sends <paramref name="requests"/>, then what each answer left unprocessed, up to <paramref name="retries"/>
    /// more times, and returns what is still left.
    /// </summary>
    internal static async Task<List<T>> SendAsync<T>(List<T> requests, Func<List<T>, Task<List<T>>> send,
        int retries, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var pending = requests;
        for (var attempt = 0; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            pending = await send(pending).ConfigureAwait(false);
            if (pending.Count == 0 || attempt >= retries)
                return pending;
            await Task.Delay(GetDelay(attempt, Random.Shared), timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    // Task.Delay does not wait at all for less than a millisecond, so each wait is at least one.
    internal static readonly TimeSpan MinDelay = TimeSpan.FromMilliseconds(1);

    internal static TimeSpan GetDelay(int attempt, Random random)
    {
        var limit = Math.Min(MaxDelay.TotalMilliseconds, BaseDelay.TotalMilliseconds * Math.Pow(2, attempt));
        return TimeSpan.FromMilliseconds(Math.Max(MinDelay.TotalMilliseconds, random.NextDouble() * limit));
    }
}
