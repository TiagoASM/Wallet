using Microsoft.Extensions.DependencyInjection;

namespace Wallet.Fraud.Infrastructure;

/// <summary>Redis counters, the decision audit in Oracle and the Kafka wiring are added in the next steps.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services) => services;
}