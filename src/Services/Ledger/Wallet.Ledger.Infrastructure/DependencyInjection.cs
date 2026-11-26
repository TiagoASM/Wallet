using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Ledger.Infrastructure.Persistence;

namespace Wallet.Ledger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<LedgerDbContext>(options => options.UseOracle(
            connectionString,
            oracle => oracle.MigrationsHistoryTable("__EF_MIGRATIONS_HISTORY", LedgerDbContext.Schema)));

        return services;
    }
}
