using Amazon;
using Amazon.Runtime;
using Amazon.SQS;
using Bogus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dactro.Core.UnitTests.Configuration;

public sealed class DactroBuilderExtensionsTests
{
    private readonly Faker _faker = new() { Random = new Randomizer(20261231) };

    [Fact]
    public void AddAwsClient_SettingsSet_CopiesThemToClientConfig()
    {
        var retries = _faker.Random.Int(0, DactroRetryOptions.MaxErrorRetryLimit);
        var config = CreateConfig(options =>
        {
            options.Region = "af-south-1";
            options.Retry.MaxErrorRetry = retries;
            options.Retry.Mode = RequestRetryMode.Adaptive;
        });

        Assert.Equal(RegionEndpoint.AFSouth1, config.RegionEndpoint);
        Assert.Null(config.ServiceURL);
        Assert.Equal(retries, config.MaxErrorRetry);
        Assert.Equal(RequestRetryMode.Adaptive, config.RetryMode);
    }

    [Fact]
    public void AddAwsClient_ServiceUrlSet_KeepsRegionForSigning()
    {
        var config = CreateConfig(options =>
        {
            options.Region = "eu-west-1";
            options.ServiceUrl = new Uri("http://localhost:4566");
        });

        Assert.Equal("http://localhost:4566/", config.ServiceURL);
        Assert.Equal("eu-west-1", config.AuthenticationRegion);
    }

    [Fact]
    public void AddAwsClient_NoSettings_KeepsSdkDefaults()
    {
        var defaults = new AmazonSQSConfig();

        var config = CreateConfig(_ => { });

        Assert.Null(config.ServiceURL);
        Assert.Equal(defaults.MaxErrorRetry, config.MaxErrorRetry);
        Assert.Equal(defaults.RetryMode, config.RetryMode);
    }

    [Fact]
    public void AddAwsClient_ResolvedTwice_CreatesClientOnceOnFirstUse()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var calls = 0;

        builder.Services.AddDactro(builder.Configuration)
            .AddAwsClient<IAmazonSQS, AmazonSQSConfig>(_ => { calls++; return Mock.Of<IAmazonSQS>(); })
            .AddAwsClient<IAmazonSQS, AmazonSQSConfig>(_ => { calls++; return Mock.Of<IAmazonSQS>(); });

        Assert.Single(builder.Services, d => d.ServiceType == typeof(IAmazonSQS));
        using var host = builder.Build();
        Assert.Equal(0, calls);
        Assert.Same(host.Services.GetRequiredService<IAmazonSQS>(), host.Services.GetRequiredService<IAmazonSQS>());
        Assert.Equal(1, calls);
    }

    [Fact]
    public void AddAwsClient_ApplicationRegisteredClient_KeepsApplicationClient()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var client = Mock.Of<IAmazonSQS>();
        builder.Services.AddSingleton(client);

        builder.Services.AddDactro(builder.Configuration)
            .AddAwsClient<IAmazonSQS, AmazonSQSConfig>(_ => Mock.Of<IAmazonSQS>());

        using var host = builder.Build();
        Assert.Same(client, host.Services.GetRequiredService<IAmazonSQS>());
    }

    [Fact]
    public void AddAwsClient_NullArguments_ThrowsArgumentNullException()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var dactro = builder.Services.AddDactro(builder.Configuration);

        Assert.Throws<ArgumentNullException>(() => dactro.AddAwsClient<IAmazonSQS, AmazonSQSConfig>(null!));
        Assert.Throws<ArgumentNullException>(() => dactro.AddAwsClient<IAmazonSQS>(null!));
        Assert.Throws<ArgumentNullException>(() =>
            ((DactroBuilder)null!).AddAwsClient<IAmazonSQS, AmazonSQSConfig>(_ => Mock.Of<IAmazonSQS>()));
    }

    private static AmazonSQSConfig CreateConfig(Action<DactroOptions> configure)
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        AmazonSQSConfig? captured = null;
        builder.Services.AddDactro(builder.Configuration, configure)
            .AddAwsClient<IAmazonSQS, AmazonSQSConfig>(config => { captured = config; return Mock.Of<IAmazonSQS>(); });

        using var host = builder.Build();
        host.Services.GetRequiredService<IAmazonSQS>();
        return captured!;
    }
}
