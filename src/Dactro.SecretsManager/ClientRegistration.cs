using Amazon.SecretsManager;

namespace Dactro;

public static class SecretsManagerClientRegistration
{
    /// <summary>Register the native SecretsManager client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddSecretsManager(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSecretsManager>(_ => new AmazonSecretsManagerClient());
}
