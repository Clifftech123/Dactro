using Amazon.EventBridge;
using Dactro.Testing;

namespace Dactro.EventBridge.UnitTests.Configuration;

public sealed class EventBridgeBuilderExtensionsTests
{
    [Fact]
    public void AddEventBridge_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonEventBridge>(builder => builder.AddEventBridge());

    [Fact]
    public void AddEventBridge_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonEventBridge>(builder => builder.AddEventBridge());
}
