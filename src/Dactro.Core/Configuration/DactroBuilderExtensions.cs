using Amazon.Runtime;
using Dactro.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace Dactro;

/// <summary>
/// Registers AWS SDK clients with a <see cref="DactroBuilder"/>.
/// </summary>
public static class DactroBuilderExtensions
{
    /// <summary>
    /// The <see cref="AddAwsClient{TClient, TConfig}"/> operation registers an AWS SDK client that uses the
    /// shared <see cref="DactroOptions"/>. The client is a singleton that is created on first use, and a client
    /// the application registered before is kept.
    /// </summary>
    /// <remarks>
    /// The Region, service URL and retry settings are copied to a new <typeparamref name="TConfig"/> before
    /// <paramref name="create"/> runs. Credentials are found the way the AWS SDK finds them.
    /// </remarks>
    /// <typeparam name="TClient">
    /// The interface of the client, such as <c>IAmazonS3</c>.
    /// </typeparam>
    /// <typeparam name="TConfig">
    /// The settings class of the client, such as <c>AmazonS3Config</c>.
    /// </typeparam>
    /// <param name="builder">
    /// The <see cref="DactroBuilder"/> to add the client to.
    /// </param>
    /// <param name="create">
    /// Creates the client from its settings.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>, so more services can be added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="create"/> is <c>null</c>.
    /// </exception>
    public static DactroBuilder AddAwsClient<TClient, TConfig>(this DactroBuilder builder,
        Func<TConfig, TClient> create)
        where TClient : class
        where TConfig : ClientConfig, new()
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(create);
        builder.Services.TryAddSingleton(services =>
        {
            var config = new TConfig();
            services.GetRequiredService<IOptions<DactroOptions>>().Value.ApplyTo(config);
            return create(config);
        });
        return builder;
    }

    /// <summary>
    /// The <see cref="AddAwsClient{TClient}"/> operation registers an AWS SDK client that the application
    /// creates itself. The client is a singleton that is created on first use, and a client the application
    /// registered before is kept.
    /// </summary>
    /// <remarks>
    /// The shared <see cref="DactroOptions"/> are not applied. Use
    /// <see cref="AddAwsClient{TClient, TConfig}"/> to apply them.
    /// </remarks>
    /// <typeparam name="TClient">
    /// The interface of the client, such as <c>IAmazonS3</c>.
    /// </typeparam>
    /// <param name="builder">
    /// The <see cref="DactroBuilder"/> to add the client to.
    /// </param>
    /// <param name="factory">
    /// Creates the client.
    /// </param>
    /// <returns>
    /// The same <see cref="DactroBuilder"/>, so more services can be added.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="factory"/> is <c>null</c>.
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
