using Amazon.SimpleEmailV2;
using Dactro.Testing;

namespace Dactro.SES.UnitTests.Configuration;

public sealed class SESBuilderExtensionsTests
{
    [Fact]
    public void AddSES_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleEmailServiceV2>(builder => builder.AddSES());

    [Fact]
    public void AddSES_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleEmailServiceV2>(builder => builder.AddSES());
}
