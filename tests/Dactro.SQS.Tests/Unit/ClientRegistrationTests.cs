using Amazon.SQS;
using Dactro.Tests;

namespace Dactro.SQS.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSQS>(builder => builder.AddSQS());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSQS>(builder => builder.AddSQS());
}
