using Microsoft.Extensions.DependencyInjection;
using Wallet.Contracts;

namespace Wallet.Messaging.Consumers;

/// <summary>"Events of this type on this topic go to this handler". Registered by <c>AddEventHandler</c>.</summary>
internal sealed record EventSubscription(
    string Topic,
    Type EventType,
    string Consumer,
    Func<IServiceProvider, IntegrationEvent, CancellationToken, Task> Handle)
{
    public static EventSubscription For<TEvent, THandler>(string topic)
        where TEvent : IntegrationEvent
        where THandler : IIntegrationEventHandler<TEvent> =>
        new(
            topic,
            typeof(TEvent),
            typeof(THandler).Name,
            // Built once here, so dispatching needs no reflection.
            (services, integrationEvent, cancellationToken) =>
                services.GetRequiredService<THandler>().HandleAsync((TEvent)integrationEvent, cancellationToken));
}
