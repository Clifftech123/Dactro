namespace Dactro.S3;

/// <summary>
/// Settings for a new general purpose bucket.
/// </summary>
public sealed class S3CreateBucketOptions
{
    /// <summary>
    /// Gets or sets whether Object Lock is turned on, so objects can have legal holds and retention. It also turns on
    /// versioning, and cannot be turned off later. The default is <c>false</c>.
    /// </summary>
    public bool ObjectLockEnabled { get; set; }

    /// <summary>
    /// Gets or sets who owns the objects written to the bucket. The AWS default is
    /// <see cref="ObjectOwnership.BucketOwnerEnforced"/>: the bucket owner owns every object and ACLs are turned off.
    /// </summary>
    public ObjectOwnership? ObjectOwnership { get; set; }

    /// <summary>
    /// Gets or sets the namespace the name belongs to. The default, <see cref="BucketNamespace.Global"/>, is shared by
    /// every AWS account. In <see cref="BucketNamespace.AccountRegional"/> only your account can create names, which
    /// end with the account ID, the Region and <c>-an</c>, such as <c>logs-111122223333-eu-west-1-an</c>.
    /// </summary>
    public BucketNamespace? Namespace { get; set; }

    /// <summary>
    /// Gets the tags of the bucket, at most 50.
    /// </summary>
    public IDictionary<string, string> Tags { get; } = new Dictionary<string, string>(StringComparer.Ordinal);
}
