using Amazon.S3;
using Dactro.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dactro.S3.UnitTests.Configuration;

public sealed class S3BuilderExtensionsTests
{
    [Fact]
    public void AddS3_CalledTwice_RegistersOneLazySingleton() =>
        ClientRegistrationAssert.RegistersOneLazySingleton<IAmazonS3>(builder => builder.AddS3());

    [Fact]
    public void AddS3_ApplicationRegisteredClient_KeepsApplicationClient() =>
        ClientRegistrationAssert.KeepsTheApplicationClient<IAmazonS3>(builder => builder.AddS3());

    [Fact]
    public void AddS3_CalledTwice_RegistersOneStorageAndBucketClientOnTheSdkClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var sdk = Mock.Of<IAmazonS3>();
        builder.Services.AddSingleton(sdk);

        builder.Services.AddDactro(builder.Configuration).AddS3().AddS3();

        Assert.Single(builder.Services, d => d.ServiceType == typeof(IS3StorageClient));
        Assert.Single(builder.Services, d => d.ServiceType == typeof(IS3BucketClient));
        using var host = builder.Build();
        Assert.IsType<S3StorageClient>(host.Services.GetRequiredService<IS3StorageClient>());
        Assert.IsType<S3BucketClient>(host.Services.GetRequiredService<IS3BucketClient>());
        Assert.Same(sdk, host.Services.GetRequiredService<IAmazonS3>());
    }

    [Fact]
    public void AddS3_ApplicationRegisteredStorageClient_KeepsApplicationStorageClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var storage = Mock.Of<IS3StorageClient>();
        builder.Services.AddSingleton(storage);

        builder.Services.AddDactro(builder.Configuration).AddS3();

        using var host = builder.Build();
        Assert.Same(storage, host.Services.GetRequiredService<IS3StorageClient>());
    }

    [Fact]
    public void AddS3_ApplicationRegisteredBucketClient_KeepsApplicationBucketClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var buckets = Mock.Of<IS3BucketClient>();
        builder.Services.AddSingleton(buckets);

        builder.Services.AddDactro(builder.Configuration).AddS3();

        using var host = builder.Build();
        Assert.Same(buckets, host.Services.GetRequiredService<IS3BucketClient>());
    }

    [Fact]
    public void AddS3_ServiceUrlSet_UsesPathStyleAddresses()
    {
        var config = CreateSdkConfig(options =>
        {
            options.Region = "eu-west-1";
            options.ServiceUrl = new Uri("http://localhost:4566");
        });

        Assert.True(config.ForcePathStyle);
    }

    [Fact]
    public void AddS3_NoServiceUrl_KeepsVirtualHostedAddresses()
    {
        var config = CreateSdkConfig(options => options.Region = "eu-west-1");

        Assert.False(config.ForcePathStyle);
    }

    private static AmazonS3Config CreateSdkConfig(Action<DactroOptions> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Services.AddDactro(builder.Configuration, configure).AddS3();
        using var host = builder.Build();
        return (AmazonS3Config)host.Services.GetRequiredService<IAmazonS3>().Config;
    }
}
