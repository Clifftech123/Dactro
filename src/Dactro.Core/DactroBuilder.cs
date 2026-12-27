using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dactro;

public sealed class DactroBuilder
{
    internal DactroBuilder(IServiceCollection services, IConfiguration configuration)
    {
        Services = services;
        Configuration = configuration;
    }

    public IServiceCollection Services { get; }
    private IConfiguration Configuration { get; }

    public void Bind<T>(string section) where T : class
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(section);
        // ASVS 2.2.1: bind only an explicitly selected section and validate at host startup.
        Services.AddOptions<T>()
            .Bind(Configuration.GetRequiredSection(section))
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }
}

public static class DactroRegistration
{
    public static DactroBuilder AddDactro(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        return new DactroBuilder(services, configuration);
    }
}
