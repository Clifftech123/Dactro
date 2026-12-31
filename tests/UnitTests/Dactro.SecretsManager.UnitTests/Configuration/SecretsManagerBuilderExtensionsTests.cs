using Amazon.SecretsManager;
using Dactro.Testing;

namespace Dactro.SecretsManager.UnitTests.Configuration;

public sealed class SecretsManagerBuilderExtensionsTests
{
    [Fact]
    public void AddSecretsManager_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSecretsManager>(builder => builder.AddSecretsManager());

    [Fact]
    public void AddSecretsManager_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSecretsManager>(builder => builder.AddSecretsManager());
}
