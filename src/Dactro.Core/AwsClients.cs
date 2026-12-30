using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dactro;

/// <summary>Registers AWS SDK clients.</summary>
public static class AwsClients
{
    /// <summary>
    /// The <see cref="AddAwsClient{TClient}"/> operation registers an AWS SDK client as a singleton that is
    /// created on first use. A client the application registered before is kept.
    /// </summary>
    /// <typeparam name="TClient">
    /// The interface of the client.
    /// </typeparam>
    /// <param name="builder">
    /// The Dactro builder.
    /// </param>
    /// <param name="factory">
    /// Creates the client.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// A parameter is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddAwsClient<TClient>(this DactroBuilder builder,
        Func<IServiceProvider, TClient> factory) where TClient : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(factory);
        builder.Services.TryAddSingleton(factory);
        return builder;
    }
}
