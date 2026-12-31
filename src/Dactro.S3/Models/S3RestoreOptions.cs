namespace Dactro.S3;

/// <summary>
/// Options for <see cref="IS3StorageClient.RestoreAsync"/>.
/// </summary>
public sealed class S3RestoreOptions
{
    /// <summary>
    /// Gets or sets how fast AWS restores the object: <see cref="GlacierJobTier.Expedited"/>,
    /// <see cref="GlacierJobTier.Standard"/> or <see cref="GlacierJobTier.Bulk"/>. Faster tiers cost more. When it
    /// is not set, AWS uses <see cref="GlacierJobTier.Standard"/>.
    /// </summary>
    public GlacierJobTier? Tier { get; set; }

    /// <summary>
    /// Gets or sets the version to restore. When it is not set, the current version is restored.
    /// </summary>
    public string? VersionId { get; set; }
}
