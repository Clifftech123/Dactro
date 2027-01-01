namespace Dactro.S3;

/// <summary>
/// How long an object version is protected from being deleted or overwritten, with S3 Object Lock.
/// </summary>
/// <param name="Mode">
/// <see cref="ObjectLockRetentionMode.Governance"/>, which users with <c>s3:BypassGovernanceRetention</c> can lift, or
/// <see cref="ObjectLockRetentionMode.Compliance"/>, which nobody can lift or shorten, not even the root user.
/// </param>
/// <param name="RetainUntil">
/// When the protection ends.
/// </param>
public sealed record S3ObjectRetention(ObjectLockRetentionMode Mode, DateTimeOffset RetainUntil);
