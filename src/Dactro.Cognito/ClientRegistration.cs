using Amazon.CognitoIdentityProvider;

namespace Dactro;

public static class CognitoClientRegistration
{
    /// <summary>Register the native Cognito client using the SDK's default resolution chain.</summary>
    public static DactroBuilder AddCognito(this DactroBuilder builder) =>
        builder.AddAwsClient<IAmazonCognitoIdentityProvider>(_ => new AmazonCognitoIdentityProviderClient());
}
