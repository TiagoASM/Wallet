using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Contracts.Fraud;
using Wallet.Contracts.Ledger;
using Wallet.Messaging;
using Wallet.Payments.Infrastructure.Messaging;
using Wallet.Payments.Application.Abstractions;
using Wallet.Payments.Infrastructure.Persistence;
using Wallet.Payments.Infrastructure.Persistence.Queries;
using Wallet.Payments.Infrastructure.Persistence.Repositories;
using Wallet.Web.Idempotency;

namespace Wallet.Payments.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<PaymentsDbContext>(options => PaymentsDbContextOptions.Configure(options, connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PaymentsDbContext>());
        services.AddScoped<ITransferRepository, TransferRepository>();
        services.AddScoped<ITransferQueries, TransferQueries>();
        services.AddIdempotency<PaymentsDbContext>();

        return services;
    }

    /// <summary>Sends the Payments outbox to Kafka. Only for the API: the migration worker has no Kafka.</summary>
    public static IServiceCollection AddOutboxPublishing(this IServiceCollection services) =>
        services.AddOutboxPublisher<PaymentsDbContext>();

    /// <summary>Reads the events Payments reacts to (Ledger's answers) from Kafka. Only for the API.</summary>
    public static IServiceCollection AddEventConsumers(this IServiceCollection services) =>
        services
            .AddKafkaConsumer<PaymentsDbContext>("payments")
            .AddEventHandler<FundsReserved, FundsReservedHandler>(Topics.FundsReserved)
            .AddEventHandler<ReservationFailed, ReservationFailedHandler>(Topics.ReservationFailed)
            .AddEventHandler<FraudDecided, FraudDecidedHandler>(Topics.FraudDecided)
            .AddEventHandler<TransferSettled, TransferSettledHandler>(Topics.Settled)
            .AddEventHandler<HoldReleased, HoldReleasedHandler>(Topics.Released);
}
