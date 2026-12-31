using Amazon.CognitoIdentityProvider;
using Dactro.Testing;

namespace Dactro.Cognito.UnitTests.Configuration;

public sealed class CognitoBuilderExtensionsTests
{
    [Fact]
    public void AddCognito_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonCognitoIdentityProvider>(builder => builder.AddCognito());

    [Fact]
    public void AddCognito_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonCognitoIdentityProvider>(builder => builder.AddCognito());
}
