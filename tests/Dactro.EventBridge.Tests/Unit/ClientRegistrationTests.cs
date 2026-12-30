using Amazon.EventBridge;
using Dactro.Tests;

namespace Dactro.EventBridge.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonEventBridge>(builder => builder.AddEventBridge());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonEventBridge>(builder => builder.AddEventBridge());
}
