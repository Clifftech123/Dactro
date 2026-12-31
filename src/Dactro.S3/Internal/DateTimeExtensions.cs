namespace Dactro.S3.Internal;

/// <summary>
/// Converts the times the AWS SDK returns.
/// </summary>
internal static class DateTimeExtensions
{
    // S3 reports times in UTC; a value without a kind is read as UTC rather than as local time.
    internal static DateTimeOffset? ToUtcDateTimeOffset(this DateTime? value) =>
        value switch
        {
            null => null,
            { Kind: DateTimeKind.Local } local => new DateTimeOffset(local.ToUniversalTime()),
            { } other => new DateTimeOffset(DateTime.SpecifyKind(other, DateTimeKind.Utc)),
        };
}
