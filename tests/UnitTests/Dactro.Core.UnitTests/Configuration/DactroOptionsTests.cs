using Amazon.Runtime;
using Bogus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dactro.Core.UnitTests.Configuration;

public sealed class DactroOptionsTests
{
    private static readonly string[] Regions =
        ["us-east-1", "eu-west-1", "af-south-1", "ap-southeast-2", "us-gov-west-1"];

    private readonly Faker _faker = new() { Random = new Randomizer(20261231) };

    [Fact]
    public async Task AddDactro_DactroSection_BindsEverySetting()
    {
        var region = _faker.PickRandom(Regions);
        var retries = _faker.Random.Int(0, DactroRetryOptions.MaxErrorRetryLimit);
        using var host = Build(new()
        {
            ["Dactro:Region"] = region,
            ["Dactro:ServiceUrl"] = "http://localhost:4566",
            ["Dactro:Retry:MaxErrorRetry"] = retries.ToString(),
            ["Dactro:Retry:Mode"] = "Adaptive",
        });

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<DactroOptions>>().Value;
        Assert.Equal(region, options.Region);
        Assert.Equal(new Uri("http://localhost:4566"), options.ServiceUrl);
        Assert.Equal(retries, options.Retry.MaxErrorRetry);
        Assert.Equal(RequestRetryMode.Adaptive, options.Retry.Mode);
        await host.StopAsync();
    }

    [Fact]
    public async Task AddDactro_NoDactroSection_StartsWithSdkDefaults()
    {
        using var host = Build([]);

        await host.StartAsync();

        var options = host.Services.GetRequiredService<IOptions<DactroOptions>>().Value;
        Assert.Null(options.Region);
        Assert.Null(options.ServiceUrl);
        Assert.Null(options.Retry.MaxErrorRetry);
        await host.StopAsync();
    }

    [Fact]
    public async Task AddDactro_SettingsInCode_OverrideConfiguration()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration["Dactro:Region"] = "eu-west-1";
        builder.Services.AddDactro(builder.Configuration, options => options.Region = "af-south-1");

        using var host = builder.Build();
        await host.StartAsync();

        Assert.Equal("af-south-1", host.Services.GetRequiredService<IOptions<DactroOptions>>().Value.Region);
        await host.StopAsync();
    }

    [Theory]
    [InlineData("Dactro:Region", "Europe")]
    [InlineData("Dactro:Region", "EU-WEST-1")]
    [InlineData("Dactro:Region", "eu-west-1 ")]
    [InlineData("Dactro:Region", "xx-west-9")]
    [InlineData("Dactro:ServiceUrl", "http://example.com")]
    [InlineData("Dactro:ServiceUrl", "https://user:secret@example.com")]
    [InlineData("Dactro:ServiceUrl", "https://example.com/?token=1")]
    [InlineData("Dactro:ServiceUrl", "https://example.com/#part")]
    [InlineData("Dactro:ServiceUrl", "ftp://localhost")]
    [InlineData("Dactro:Retry:MaxErrorRetry", "-1")]
    [InlineData("Dactro:Retry:MaxErrorRetry", "11")]
    public async Task AddDactro_InvalidSetting_StopsHostFromStarting(string key, string value)
    {
        using var host = Build(new() { [key] = value });

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task AddDactro_UnknownRegionName_StopsHostFromStarting()
    {
        using var host = Build(new() { ["Dactro:Region"] = _faker.Lorem.Word() });

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    private static IHost Build(Dictionary<string, string?> settings)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(settings);
        builder.Services.AddDactro(builder.Configuration);
        return builder.Build();
    }
}
