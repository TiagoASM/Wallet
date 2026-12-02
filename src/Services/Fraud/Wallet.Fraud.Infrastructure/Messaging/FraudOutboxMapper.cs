using Wallet.Contracts;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using DomainEvents = Wallet.Fraud.Domain.Decisions;
using IntegrationEvents = Wallet.Contracts.Fraud;

namespace Wallet.Fraud.Infrastructure.Messaging;

/// <summary>
/// Decides which domain events leave Fraud and what they look like outside. The key is the source account id, so
/// every event about one account's transfers stays in order.
/// </summary>
internal static class FraudOutboxMapper
{
    public static OutboxMessage? ToOutboxMessage(IDomainEvent domainEvent) => domainEvent switch
    {
        DomainEvents.FraudDecided decided => OutboxMessage.From(
            Topics.FraudDecided,
            decided.SourceAccountId.ToString(),
            new IntegrationEvents.FraudDecided
            {
                OccurredAt = decided.OccurredAt,
                CorrelationId = decided.TransferId,
                TransferId = decided.TransferId,
                SourceAccountId = decided.SourceAccountId,
                Outcome = decided.Outcome.ToString(),
                Score = decided.Score,
                Reasons = decided.Reasons,
            }),
        _ => null,
    };
}
