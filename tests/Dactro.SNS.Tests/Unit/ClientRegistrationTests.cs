using Amazon.SimpleNotificationService;
using Dactro.Tests;

namespace Dactro.SNS.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleNotificationService>(builder => builder.AddSNS());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleNotificationService>(builder => builder.AddSNS());
}
