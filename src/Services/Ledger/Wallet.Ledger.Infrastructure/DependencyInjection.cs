using Microsoft.Extensions.DependencyInjection;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Infrastructure.Persistence;
using Wallet.Ledger.Infrastructure.Persistence.Queries;
using Wallet.Ledger.Infrastructure.Persistence.Repositories;

namespace Wallet.Ledger.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<LedgerDbContext>(options => LedgerDbContextOptions.Configure(options, connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<LedgerDbContext>());
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IAccountQueries, AccountQueries>();
        services.AddScoped<ILedgerTransactionRepository, LedgerTransactionRepository>();

        return services;
    }
}
