using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Dactro.Core.UnitTests.Configuration;

public sealed class DactroServiceCollectionExtensionsTests
{
    [Fact]
    public void AddDactro_NullServicesOrConfiguration_ThrowsArgumentNullException()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);

        Assert.Throws<ArgumentNullException>(() => ((IServiceCollection)null!).AddDactro(builder.Configuration));
        Assert.Throws<ArgumentNullException>(() => builder.Services.AddDactro(null!));
    }

    [Fact]
    public async Task AddDactro_CalledTwice_RegistersValidatorOnce()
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
