using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Dactro;

/// <summary>
/// Collects the AWS services of an application.
/// <see cref="DactroServiceCollectionExtensions.AddDactro"/> creates it.
/// </summary>
public sealed class DactroBuilder
{
    internal DactroBuilder(IServiceCollection services, IConfiguration configuration)
    {
        Services = services;
        Configuration = configuration;
    }

    /// <summary>
    /// Gets the services of the application.
    /// </summary>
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
