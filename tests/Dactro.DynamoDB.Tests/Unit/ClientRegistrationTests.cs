using Amazon.DynamoDBv2;
using Dactro.Tests;

namespace Dactro.DynamoDB.Tests;

public sealed class ClientRegistrationTests
{
    [Fact]
    public void RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonDynamoDB>(builder => builder.AddDynamoDB());

    [Fact]
    public void KeepsTheApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonDynamoDB>(builder => builder.AddDynamoDB());
}
