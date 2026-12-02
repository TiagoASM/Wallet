using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Wallet.Contracts;
using Wallet.Contracts.Ledger;
using Wallet.Contracts.Transfers;
using Wallet.Fraud.Application.Abstractions;
using Wallet.Fraud.Domain.Decisions;
using Wallet.Fraud.Infrastructure.Messaging;
using Wallet.Fraud.Infrastructure.Persistence;
using Wallet.Fraud.Infrastructure.Persistence.Repositories;
using Wallet.Fraud.Infrastructure.Redis;
using Wallet.Messaging;

namespace Wallet.Fraud.Infrastructure;

public static class DependencyInjection
{
    /// <summary>The decision audit in Oracle. Also used by the migration worker.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<FraudDbContext>(options => FraudDbContextOptions.Configure(options, connectionString));
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<FraudDbContext>());
        services.AddScoped<IFraudDecisionRepository, FraudDecisionRepository>();
        services.AddScoped<IAccountOwners, AccountOwners>();

        return services;
    }

    /// <summary>
    /// The rule settings from the <c>Fraud</c> configuration section (defaults: CLAUDE.md section 2.3). A setting
    /// that makes no sense stops the service at start-up instead of producing odd decisions.
    /// </summary>
    public static IServiceCollection AddFraudPolicy(this IServiceCollection services)
    {
        services.AddOptions<FraudPolicy>()
            .BindConfiguration("Fraud")
            .Validate(policy => !policy.Problems().Any(), "The Fraud configuration section is invalid: check points and scores.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<FraudPolicy>>().Value);

        return services;
    }

    /// <summary>The Redis counters. The address comes from Aspire's <c>WithReference(redis)</c>. API only.</summary>
    public static IServiceCollection AddRiskCounters(this IServiceCollection services)
    {
        // One multiplexer per app: it is thread-safe and keeps its connections open.
        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            var connectionString = provider.GetRequiredService<IConfiguration>().GetConnectionString("redis")
                ?? throw new InvalidOperationException("Redis connection string 'redis' is missing. Add WithReference(redis) in the AppHost.");
            var options = ConfigurationOptions.Parse(connectionString);
            // Keep retrying in the background instead of failing the start when Redis is not up yet.
            options.AbortOnConnectFail = false;
            return ConnectionMultiplexer.Connect(options);
        });
        services.AddSingleton<IRiskCounters, RedisRiskCounters>();

        return services;
    }

    /// <summary>Sends the Fraud outbox to Kafka. Only for the API: the migration worker has no Kafka.</summary>
    public static IServiceCollection AddOutboxPublishing(this IServiceCollection services) =>
        services.AddOutboxPublisher<FraudDbContext>();

    /// <summary>
    /// Reads every requested transfer (its own consumer group, next to Ledger's) and the accounts Ledger opens, to
    /// know who owns them. API only.
    /// </summary>
    public static IServiceCollection AddEventConsumers(this IServiceCollection services) =>
        services
            .AddKafkaConsumer<FraudDbContext>("fraud")
            .AddEventHandler<TransferRequested, TransferRequestedHandler>(Topics.TransfersRequested)
            .AddEventHandler<AccountOpened, AccountOpenedHandler>(Topics.AccountOpened);
}
