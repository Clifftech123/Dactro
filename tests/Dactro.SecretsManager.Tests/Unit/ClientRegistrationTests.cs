using Amazon.SecretsManager;
using Dactro.Tests;

namespace Dactro.SecretsManager.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSecretsManager>(builder => builder.AddSecretsManager());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSecretsManager>(builder => builder.AddSecretsManager());
}
