using System.ComponentModel.DataAnnotations;
using Amazon.S3;
using Dactro;
using Dactro.S3;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

public class RegistrationTests
{
    public sealed class Settings
    {
        [Required] public string Bucket { get; set; } = "";
    }

    [Fact]
    public async Task InvalidConfigurationFailsAtHostStart()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration["Files:Bucket"] = " ";
        builder.Services.AddSingleton(Mock.Of<IAmazonS3>());
        builder.Services.AddDactro(builder.Configuration).AddS3<Settings>("Files");
        using var host = builder.Build();
        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public void RawClientRemainsAvailable()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration["Files:Bucket"] = "example";
        var sdk = Mock.Of<IAmazonS3>();
        builder.Services.AddSingleton(sdk);
        builder.Services.AddDactro(builder.Configuration).AddS3<Settings>("Files");
        using var host = builder.Build();
        Assert.Same(sdk, host.Services.GetRequiredService<IAmazonS3>());
        Assert.NotNull(host.Services.GetRequiredService<IS3Storage<Settings>>());
    }
}
