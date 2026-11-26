using Microsoft.Extensions.DependencyInjection;
using Wallet.Ledger.Infrastructure.Persistence;

namespace Wallet.Ledger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<LedgerDbContext>(options => LedgerDbContextOptions.Configure(options, connectionString));

        return services;
    }
}
