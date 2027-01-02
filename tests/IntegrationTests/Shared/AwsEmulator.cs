using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;

namespace Dactro.Testing;

/// <summary>
/// The one AWS Emulator every integration test shares. <c>./scripts/test.sh</c> starts it before the run.
/// </summary>
/// <remarks>
/// The emulator writes fresh keys and a fresh certificate on each start, under
/// <c>~/.aws/emulator/&lt;port&gt;/</c>. They are read here, and only that certificate is trusted, so TLS checks
/// stay on. Tests never reach a real AWS account.
/// </remarks>
public sealed class AwsEmulator
{
    private const string Region = "us-east-1";

    private readonly AWSCredentials _credentials;
    private readonly EmulatorHttpClientFactory _httpClientFactory;

    public AwsEmulator()
    {
        var port = Environment.GetEnvironmentVariable("DACTRO_EMULATOR_PORT") ?? "9297";
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".aws", "emulator",
            port);
        var credentialsFile = Path.Combine(folder, "emulator_credentials");
        if (!File.Exists(credentialsFile))
            throw new InvalidOperationException(
                $"AWS Emulator is not running on port {port}. Start it with ./scripts/emulator.sh start.");

        var profiles = new SharedCredentialsFile(credentialsFile);
        var profile = profiles.ListProfiles().Single();
        _credentials = profile.GetAWSCredentials(profiles);
        _httpClientFactory = new EmulatorHttpClientFactory(Path.Combine(folder, "ca.pem"));
        ServiceUrl = new Uri($"https://127.0.0.1:{port}");
    }

    /// <summary>Gets the address of the emulator.</summary>
    public Uri ServiceUrl { get; }

    /// <summary>Creates an <see cref="HttpClient"/> that trusts the emulator, for calls such as presigned URLs.</summary>
    public HttpClient CreateHttpClient() => _httpClientFactory.CreateHttpClient();

    /// <summary>Gets the emulator's keys, which sign every request.</summary>
    public AWSCredentials Credentials => _credentials;

    /// <summary>
    /// Points the settings of any AWS SDK client at the emulator, so a client for another service can be created
    /// with <see cref="Credentials"/>.
    /// </summary>
    public TConfig Configure<TConfig>(TConfig config) where TConfig : ClientConfig
    {
        config.ServiceURL = ServiceUrl.AbsoluteUri;
        config.AuthenticationRegion = Region;
        config.HttpClientFactory = _httpClientFactory;
        return config;
    }
}
