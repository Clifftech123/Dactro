using Amazon.SQS;
using Dactro.Testing;

namespace Dactro.SQS.UnitTests.Configuration;

public sealed class SQSBuilderExtensionsTests
{
    [Fact]
    public void AddSQS_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonSQS>(builder => builder.AddSQS());

    [Fact]
    public void AddSQS_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonSQS>(builder => builder.AddSQS());
}
