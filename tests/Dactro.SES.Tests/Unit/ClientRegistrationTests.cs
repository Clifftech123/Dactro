using Amazon.SimpleEmailV2;
using Dactro.Tests;

namespace Dactro.SES.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSimpleEmailServiceV2>(builder => builder.AddSES());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSimpleEmailServiceV2>(builder => builder.AddSES());
}
