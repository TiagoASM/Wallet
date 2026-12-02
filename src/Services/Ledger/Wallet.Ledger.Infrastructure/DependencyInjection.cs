using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Contracts.Transfers;
using Wallet.Messaging;
using Wallet.Web.Idempotency;
using Wallet.Ledger.Application.Abstractions;
using Wallet.Ledger.Infrastructure.Messaging;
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
        services.AddIdempotency<LedgerDbContext>();

        return services;
    }

    /// <summary>Sends the Ledger outbox to Kafka. Only for the API: the migration worker has no Kafka.</summary>
    public static IServiceCollection AddOutboxPublishing(this IServiceCollection services) =>
        services.AddOutboxPublisher<LedgerDbContext>();

    /// <summary>Reads the events the Ledger reacts to from Kafka. Only for the API.</summary>
    public static IServiceCollection AddEventConsumers(this IServiceCollection services) =>
        services
            .AddKafkaConsumer<LedgerDbContext>("ledger")
            .AddEventHandler<TransferRequested, TransferRequestedHandler>(Topics.TransfersRequested)
            .AddEventHandler<SettleRequested, SettleRequestedHandler>(Topics.SettleRequested)
            .AddEventHandler<ReleaseRequested, ReleaseRequestedHandler>(Topics.ReleaseRequested);
}
