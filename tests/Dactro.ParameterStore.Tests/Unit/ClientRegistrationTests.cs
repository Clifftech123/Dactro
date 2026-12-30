using Amazon.SimpleSystemsManagement;
using Dactro.Tests;

namespace Dactro.ParameterStore.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleSystemsManagement>(builder => builder.AddParameterStore());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleSystemsManagement>(builder => builder.AddParameterStore());
}
