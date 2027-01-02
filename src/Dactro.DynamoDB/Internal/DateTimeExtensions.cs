namespace Dactro.DynamoDB.Internal;

/// <summary>
/// Converts the AWS SDK's <see cref="DateTime"/> values, which are in UTC, to <see cref="DateTimeOffset"/>.
/// </summary>
internal static class DateTimeExtensions
{
    internal static DateTimeOffset? ToDateTimeOffset(this DateTime? value) =>
        value is { } time ? new DateTimeOffset(DateTime.SpecifyKind(time, DateTimeKind.Utc)) : null;
}
