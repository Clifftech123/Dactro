using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dactro;

/// <summary>
/// Collects the AWS registrations of an application. <see cref="DactroRegistration.AddDactro"/> creates it.
/// </summary>
public sealed class DactroBuilder
{
    internal DactroBuilder(IServiceCollection services, IConfiguration configuration)
    {
        Services = services;
        Configuration = configuration;
    }

    /// <summary>The services of the application.</summary>
    public IServiceCollection Services { get; }

    private IConfiguration Configuration { get; }

    /// <summary>
    /// The <see cref="Bind{T}"/> operation binds a configuration section to a settings class and checks its
    /// data annotations when the application starts.
    /// </summary>
    /// <typeparam name="T">
    /// The settings class.
    /// </typeparam>
    /// <param name="section">
    /// The name of the configuration section.
    /// </param>
    /// <exception cref="ArgumentException">
    /// <paramref name="section"/> is <c>null</c>, empty or white space.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The section does not exist.
    /// </exception>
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

/// <summary>Adds Dactro to an application.</summary>
public static class DactroRegistration
{
    /// <summary>
    /// The <see cref="AddDactro"/> operation starts the registration of AWS services.
    /// </summary>
    /// <param name="services">
    /// The services of the application.
    /// </param>
    /// <param name="configuration">
    /// The configuration of the application.
    /// </param>
    /// <returns>
    /// A <see cref="DactroBuilder"/> to add services to.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// A parameter is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddDactro(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        return new DactroBuilder(services, configuration);
    }
}
