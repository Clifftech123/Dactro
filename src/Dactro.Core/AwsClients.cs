using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dactro;

public static class AwsClients
{
    /// <summary>Register an AWS SDK client lazily, preserving an existing application registration.</summary>
    public static DactroBuilder AddAwsClient<TClient>(this DactroBuilder builder,
        Func<IServiceProvider, TClient> factory) where TClient : class
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(factory);
        builder.Services.TryAddSingleton(factory);
        return builder;
    }
}
