using System.ComponentModel.DataAnnotations;
using Bogus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dactro.Core.Tests;

public sealed class RegistrationTests
{
    private readonly Faker _faker = new() { Random = new Randomizer(20261230) };

    public sealed class Settings
    {
        [Required] public string Name { get; set; } = "";
    }

    [Fact]
    public void BindsTheChosenSection()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var name = _faker.Random.AlphaNumeric(12);
        builder.Configuration["Files:Name"] = name;

        builder.Services.AddDactro(builder.Configuration).Bind<Settings>("Files");

        using var host = builder.Build();
        Assert.Equal(name, host.Services.GetRequiredService<IOptions<Settings>>().Value.Name);
    }

    [Fact]
    public async Task InvalidSettingsStopTheHostFromStarting()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration["Files:Name"] = " ";

        builder.Services.AddDactro(builder.Configuration).Bind<Settings>("Files");

        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public void RejectsABlankSection()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var dactro = builder.Services.AddDactro(builder.Configuration);

        Assert.Throws<ArgumentException>(() => dactro.Bind<Settings>(" "));
    }

    [Fact]
    public void RejectsAMissingSection()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var dactro = builder.Services.AddDactro(builder.Configuration);

        Assert.Throws<InvalidOperationException>(() => dactro.Bind<Settings>(_faker.Random.AlphaNumeric(8)));
    }

    [Fact]
    public void RejectsMissingServicesAndConfiguration()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);

        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddDactro(builder.Configuration));
        Assert.Throws<ArgumentNullException>(() => builder.Services.AddDactro(null!));
    }

    [Fact]
    public async Task CanBeAddedMoreThanOnce()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration["Dactro:Region"] = "eu-west-1";

        builder.Services.AddDactro(builder.Configuration);
        builder.Services.AddDactro(builder.Configuration);

        Assert.Single(builder.Services, d => d.ServiceType == typeof(IValidateOptions<DactroOptions>));
        using var host = builder.Build();
        await host.StartAsync();
        Assert.Equal("eu-west-1", host.Services.GetRequiredService<IOptions<DactroOptions>>().Value.Region);
        await host.StopAsync();
    }
}
