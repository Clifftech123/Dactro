using Amazon.CognitoIdentityProvider;
using Dactro.Tests;

namespace Dactro.Cognito.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonCognitoIdentityProvider>(builder => builder.AddCognito());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonCognitoIdentityProvider>(builder => builder.AddCognito());
}
