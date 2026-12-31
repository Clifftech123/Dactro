using Amazon.SimpleSystemsManagement;
using Dactro.Testing;

namespace Dactro.ParameterStore.UnitTests.Configuration;

public sealed class ParameterStoreBuilderExtensionsTests
{
    [Fact]
    public void AddParameterStore_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleSystemsManagement>(builder => builder.AddParameterStore());

    [Fact]
    public void AddParameterStore_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleSystemsManagement>(builder => builder.AddParameterStore());
}
