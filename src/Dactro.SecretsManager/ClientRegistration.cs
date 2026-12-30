using Amazon.SecretsManager;

namespace Dactro;

/// <summary>Registers the AWS Secrets Manager client.</summary>
public static class SecretsManagerClientRegistration
{
    /// <summary>
    /// Registers the AWS Secrets Manager client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddSecretsManager(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonSecretsManager>(_ => new AmazonSecretsManagerClient());
}
