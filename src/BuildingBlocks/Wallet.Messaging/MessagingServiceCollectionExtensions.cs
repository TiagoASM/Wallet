using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;
using Wallet.Messaging.Consumers;
using Wallet.Messaging.Kafka;
using Wallet.Messaging.Outbox;

namespace Wallet.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>Registers the Kafka producer. The broker address comes from Aspire's <c>WithReference(kafka)</c>.</summary>
    public static IServiceCollection AddKafkaProducer(this IServiceCollection services)
    {
        services.AddKafkaOptions();
        // One producer per app: it is thread-safe and keeps its connections open.
        services.AddSingleton<IEventProducer, KafkaEventProducer>();
        return services;
    }

    /// <summary>
    /// Publishes the outbox of <typeparamref name="TDbContext"/> to Kafka in the background.
    /// Register in the API only (not in the migration worker). Needs a <see cref="TimeProvider"/>.
    /// </summary>
    public static IServiceCollection AddOutboxPublisher<TDbContext>(this IServiceCollection services)
        where TDbContext : DbContext
    {
        services.AddKafkaProducer();
        services.AddHostedService<OutboxPublisher<TDbContext>>();
        return services;
    }

    /// <summary>
    /// Reads Kafka in the background and dispatches events to the handlers added with
    /// <see cref="AddEventHandler{TEvent, THandler}"/>. The inbox lives in <typeparamref name="TDbContext"/>, which
    /// must apply <c>InboxMessageConfiguration</c>. API only. Needs a <see cref="TimeProvider"/>.
    /// </summary>
    /// <param name="groupId">One consumer group per service, e.g. "ledger".</param>
    public static IServiceCollection AddKafkaConsumer<TDbContext>(this IServiceCollection services, string groupId)
        where TDbContext : DbContext
    {
        services.AddKafkaOptions();
        services.AddSingleton(new KafkaConsumerSettings(groupId));
        services.AddHostedService<KafkaConsumer<TDbContext>>();
        return services;
    }

    /// <summary>Sends every <typeparamref name="TEvent"/> read from <paramref name="topic"/> to <typeparamref name="THandler"/>.</summary>
    public static IServiceCollection AddEventHandler<TEvent, THandler>(this IServiceCollection services, string topic)
        where TEvent : IntegrationEvent
        where THandler : class, IIntegrationEventHandler<TEvent>
    {
        services.AddScoped<THandler>();
        services.AddSingleton(EventSubscription.For<TEvent, THandler>(topic));
        return services;
    }

    private static void AddKafkaOptions(this IServiceCollection services) =>
        services.AddOptions<KafkaOptions>()
            .Configure<IConfiguration>((options, configuration) =>
                options.BootstrapServers = configuration.GetConnectionString("kafka") ?? string.Empty)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.BootstrapServers),
                "Kafka connection string 'kafka' is missing. Add WithReference(kafka) in the AppHost.")
            .ValidateOnStart();
}
