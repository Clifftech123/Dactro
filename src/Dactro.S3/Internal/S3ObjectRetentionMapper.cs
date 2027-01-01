namespace Dactro.S3.Internal;

/// <summary>
/// Turns the AWS SDK's <see cref="ObjectLockRetention"/> into an <see cref="S3ObjectRetention"/>.
/// </summary>
internal static class S3ObjectRetentionMapper
{
    internal static S3ObjectRetention? ToS3ObjectRetention(ObjectLockRetention? retention) =>
        retention?.Mode is { } mode && retention.RetainUntilDate.ToUtcDateTimeOffset() is { } until
            ? new S3ObjectRetention(mode, until)
            : null;
}
