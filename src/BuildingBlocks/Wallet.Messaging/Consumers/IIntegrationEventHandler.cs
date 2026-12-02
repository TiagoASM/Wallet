using Wallet.Contracts;

namespace Wallet.Messaging.Consumers;

/// <summary>
/// Reacts to one integration event read from Kafka. Runs in its own DI scope, with the service's DbContext of
/// that scope: the inbox row is already added to it, so whichever <c>SaveChanges</c> runs first commits the
/// handler's changes, its outbox rows and the inbox row together. Throw to have the event retried.
/// </summary>
public interface IIntegrationEventHandler<in TEvent>
    where TEvent : IntegrationEvent
{
    Task HandleAsync(TEvent integrationEvent, CancellationToken cancellationToken);
}
