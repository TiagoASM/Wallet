using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Payments.Infrastructure.Persistence;

namespace Wallet.Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PaymentsDbContext>(options => options.UseOracle(
            connectionString,
            oracle => oracle.MigrationsHistoryTable("__EF_MIGRATIONS_HISTORY", PaymentsDbContext.Schema)));

        return services;
    }
}
