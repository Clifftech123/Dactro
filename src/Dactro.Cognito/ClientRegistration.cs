using Amazon.CognitoIdentityProvider;

namespace Dactro;

/// <summary>Registers the Amazon Cognito client.</summary>
public static class CognitoClientRegistration
{
    /// <summary>
    /// Registers the Amazon Cognito client, which finds the region and credentials the way the AWS SDK does. A client
    /// the application registered before is kept.
    /// </summary>
    /// <param name="builder">The Dactro builder.</param>
    /// <returns>The same <see cref="DactroBuilder"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <c>null</c>.</exception>
    public static DactroBuilder AddCognito(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonCognitoIdentityProvider>(_ => new AmazonCognitoIdentityProviderClient());
}
