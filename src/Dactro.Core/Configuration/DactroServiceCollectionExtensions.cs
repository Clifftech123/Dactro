using Dactro.Internal;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dactro;

/// <summary>
/// Adds Dactro to an application.
/// </summary>
public static class DactroServiceCollectionExtensions
{
    /// <summary>
    /// The <see cref="AddDactro"/> operation adds the shared <see cref="DactroOptions"/> and starts the
    /// registration of AWS services.
    /// </summary>
    /// <remarks>
    /// The settings are read from the <see cref="DactroOptions.SectionName"/> section, which may be left out.
    /// <paramref name="configure"/> runs after the section is read, so its values win. The settings are checked
    /// when the application starts, and an <see cref="OptionsValidationException"/> will be thrown if one is wrong.
    /// Calling <see cref="AddDactro"/> more than once is allowed.
    /// </remarks>
    /// <param name="services">
    /// The services of the application.
    /// </param>
    /// <param name="configuration">
    /// The configuration of the application.
    /// </param>
    /// <param name="configure">
    /// Optional action that changes the settings in code.
    /// </param>
    /// <returns>
    /// A <see cref="DactroBuilder"/> to add AWS services to.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="configuration"/> is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddDactro(this IServiceCollection services, IConfiguration configuration,
        Action<DactroOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = services.AddOptions<DactroOptions>()
            .Bind(configuration.GetSection(DactroOptions.SectionName))
            .ValidateOnStart();
        if (configure is not null)
            options.Configure(configure);
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<DactroOptions>, DactroOptionsValidator>());

        return new DactroBuilder(services, configuration);
    }
}
