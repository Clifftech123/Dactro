using System.ComponentModel.DataAnnotations;
using Bogus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dactro.Core.UnitTests.Configuration;

public sealed class DactroBuilderTests
{
    private readonly Faker _faker = new() { Random = new Randomizer(20261230) };

    public sealed class Settings
    {
        [Required] public string Name { get; set; } = "";
    }

    [Fact]
    public void Bind_SectionExists_BindsSettings()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var name = _faker.Random.AlphaNumeric(12);
        builder.Configuration["Files:Name"] = name;

        builder.Services.AddDactro(builder.Configuration).Bind<Settings>("Files");

        using var host = builder.Build();
        Assert.Equal(name, host.Services.GetRequiredService<IOptions<Settings>>().Value.Name);
    }

    [Fact]
    public async Task Bind_InvalidSettings_StopsHostFromStarting()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration["Files:Name"] = " ";

        builder.Services.AddDactro(builder.Configuration).Bind<Settings>("Files");

        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public void Bind_BlankSectionName_ThrowsArgumentException()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var dactro = builder.Services.AddDactro(builder.Configuration);

        Assert.Throws<ArgumentException>(() => dactro.Bind<Settings>(" "));
    }

    [Fact]
    public void Bind_MissingSection_ThrowsInvalidOperationException()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        var dactro = builder.Services.AddDactro(builder.Configuration);

        Assert.Throws<InvalidOperationException>(() => dactro.Bind<Settings>(_faker.Random.AlphaNumeric(8)));
    }
}
