using Amazon.DynamoDBv2;
using Dactro.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dactro.DynamoDB.UnitTests.Configuration;

public sealed class DynamoDBBuilderExtensionsTests
{
    [Fact]
    public void AddDynamoDB_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonDynamoDB>(builder => builder.AddDynamoDB());

    [Fact]
    public void AddDynamoDB_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonDynamoDB>(builder => builder.AddDynamoDB());

    [Fact]
    public void AddDynamoDB_CalledTwice_RegistersOneItemClientOnTheSdkClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var sdk = Mock.Of<IAmazonDynamoDB>();
        builder.Services.AddSingleton(sdk);

        builder.Services.AddDactro(builder.Configuration).AddDynamoDB().AddDynamoDB();

        Assert.Single(builder.Services, d => d.ServiceType == typeof(IDynamoDBItemClient));
        using var host = builder.Build();
        Assert.IsType<DynamoDBItemClient>(host.Services.GetRequiredService<IDynamoDBItemClient>());
        Assert.Same(sdk, host.Services.GetRequiredService<IAmazonDynamoDB>());
    }

    [Fact]
    public void AddDynamoDB_ApplicationRegisteredItemClient_KeepsApplicationItemClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var items = Mock.Of<IDynamoDBItemClient>();
        builder.Services.AddSingleton(items);

        builder.Services.AddDactro(builder.Configuration).AddDynamoDB();

        using var host = builder.Build();
        Assert.Same(items, host.Services.GetRequiredService<IDynamoDBItemClient>());
    }

    [Fact]
    public void AddDynamoDB_CalledTwice_RegistersOneTableClientOnTheSdkClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Services.AddSingleton(Mock.Of<IAmazonDynamoDB>());

        builder.Services.AddDactro(builder.Configuration).AddDynamoDB().AddDynamoDB();

        Assert.Single(builder.Services, d => d.ServiceType == typeof(IDynamoDBTableClient));
        using var host = builder.Build();
        Assert.IsType<DynamoDBTableClient>(host.Services.GetRequiredService<IDynamoDBTableClient>());
    }

    [Fact]
    public void AddDynamoDB_ApplicationRegisteredTableClient_KeepsApplicationTableClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var tables = Mock.Of<IDynamoDBTableClient>();
        builder.Services.AddSingleton(Mock.Of<IAmazonDynamoDB>());
        builder.Services.AddSingleton(tables);

        builder.Services.AddDactro(builder.Configuration).AddDynamoDB();

        using var host = builder.Build();
        Assert.Same(tables, host.Services.GetRequiredService<IDynamoDBTableClient>());
    }
}
