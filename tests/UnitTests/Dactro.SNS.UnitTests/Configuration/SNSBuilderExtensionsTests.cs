using Amazon.SimpleNotificationService;
using Dactro.Testing;

namespace Dactro.SNS.UnitTests.Configuration;

public sealed class SNSBuilderExtensionsTests
{
    [Fact]
    public void AddSNS_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleNotificationService>(builder => builder.AddSNS());

    [Fact]
    public void AddSNS_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleNotificationService>(builder => builder.AddSNS());
}
