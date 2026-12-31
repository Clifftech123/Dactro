using Amazon.DynamoDBv2;
using Dactro.Testing;

namespace Dactro.DynamoDB.UnitTests.Configuration;

public sealed class DynamoDBBuilderExtensionsTests
{
    [Fact]
    public void AddDynamoDB_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonDynamoDB>(builder => builder.AddDynamoDB());

    [Fact]
    public void AddDynamoDB_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonDynamoDB>(builder => builder.AddDynamoDB());
}
