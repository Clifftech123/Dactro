using Amazon.Lambda;
using Dactro.Tests;

namespace Dactro.Lambda.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonLambda>(builder => builder.AddLambda());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonLambda>(builder => builder.AddLambda());
}
