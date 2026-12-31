using Amazon.Lambda;
using Dactro.Testing;

namespace Dactro.Lambda.UnitTests.Configuration;

public sealed class LambdaBuilderExtensionsTests
{
    [Fact]
    public void AddLambda_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonLambda>(builder => builder.AddLambda());

    [Fact]
    public void AddLambda_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonLambda>(builder => builder.AddLambda());
}
