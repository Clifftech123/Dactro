namespace Dactro;

/// <summary>
/// The settings every Dactro package shares. They apply to each AWS client that Dactro creates.
/// </summary>
/// <remarks>
/// Settings are read from the <c>Dactro</c> configuration section and are checked when the application starts.
/// A setting left empty is found the way the AWS SDK finds it: from environment variables, the shared AWS
/// profile or the instance the application runs on. Credentials never belong here; the AWS SDK finds them
/// the same way.
/// </remarks>
public sealed class DactroOptions
{
    /// <summary>
    /// The name of the configuration section the settings are read from.
    /// </summary>
    public const string SectionName = "Dactro";

    /// <summary>
    /// Gets or sets the AWS Region the clients call, such as <c>eu-west-1</c>.
    /// </summary>
    public string? Region { get; set; }

    /// <summary>
    /// Gets or sets an endpoint that replaces the AWS one, such as a local emulator. It must use HTTPS, or HTTP
    /// on the local machine, and must not contain credentials, a query or a fragment.
    /// </summary>
    /// <remarks>
    /// Set <see cref="Region"/> as well, because requests are signed for a Region.
    /// </remarks>
    public Uri? ServiceUrl { get; set; }

    /// <summary>
    /// Gets how failed requests are retried.
    /// </summary>
    public DactroRetryOptions Retry { get; } = new();
}
