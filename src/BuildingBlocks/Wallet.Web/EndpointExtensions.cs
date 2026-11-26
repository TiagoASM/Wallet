using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Wallet.Web;

public static class EndpointExtensions
{
    /// <summary>Registers every concrete <see cref="IEndpoint"/> found in <paramref name="assembly"/>.</summary>
    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        var endpoints = assembly.DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false } && type.IsAssignableTo(typeof(IEndpoint)))
            .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type));

        services.TryAddEnumerable(endpoints);

        return services;
    }

    /// <summary>Maps every registered endpoint, optionally under a shared route group.</summary>
    public static IEndpointRouteBuilder MapEndpoints(this IEndpointRouteBuilder app, RouteGroupBuilder? group = null)
    {
        IEndpointRouteBuilder target = group is null ? app : group;

        foreach (var endpoint in app.ServiceProvider.GetRequiredService<IEnumerable<IEndpoint>>())
        {
            endpoint.MapEndpoint(target);
        }

        return app;
    }
}
