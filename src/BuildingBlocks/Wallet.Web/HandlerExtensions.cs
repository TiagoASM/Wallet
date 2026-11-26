using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Wallet.SharedKernel.Messaging;

namespace Wallet.Web;

public static class HandlerExtensions
{
    private static readonly Type[] HandlerInterfaces =
    [
        typeof(ICommandHandler<>),
        typeof(ICommandHandler<,>),
        typeof(IQueryHandler<,>),
    ];

    /// <summary>
    /// Registers every command and query handler found in <paramref name="applicationAssembly"/>, so the
    /// Application layer needs no dependency-injection code of its own.
    /// </summary>
    public static IServiceCollection AddHandlers(this IServiceCollection services, Assembly applicationAssembly)
    {
        var registrations = applicationAssembly.DefinedTypes
            .Where(type => type is { IsAbstract: false, IsInterface: false })
            .SelectMany(type => type.ImplementedInterfaces
                .Where(contract => contract.IsGenericType && HandlerInterfaces.Contains(contract.GetGenericTypeDefinition()))
                .Select(contract => (contract, type)));

        foreach (var (contract, implementation) in registrations)
        {
            services.AddScoped(contract, implementation);
        }

        return services;
    }
}
