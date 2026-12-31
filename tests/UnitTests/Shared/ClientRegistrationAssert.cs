using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Moq;

namespace Dactro.Testing;

/// <summary>The two promises every client registration makes.</summary>
internal static class ClientRegistrationAssert
{
    internal static void RegistersOneLazySingleton<TClient>(Func<DactroBuilder, DactroBuilder> add)
    {
        var host = Host.CreateEmptyApplicationBuilder(null);

        add(add(host.Services.AddDactro(host.Configuration)));

        var service = Assert.Single(host.Services, d => d.ServiceType == typeof(TClient));
        Assert.Equal(ServiceLifetime.Singleton, service.Lifetime);
        Assert.NotNull(service.ImplementationFactory);
    }

    internal static void KeepsTheApplicationClient<TClient>(Func<DactroBuilder, DactroBuilder> add)
        where TClient : class
    {
        var host = Host.CreateEmptyApplicationBuilder(null);
        var client = Mock.Of<TClient>();
        host.Services.AddSingleton(client);

        add(host.Services.AddDactro(host.Configuration));

        using var app = host.Build();
        Assert.Same(client, app.Services.GetRequiredService<TClient>());
    }
}
