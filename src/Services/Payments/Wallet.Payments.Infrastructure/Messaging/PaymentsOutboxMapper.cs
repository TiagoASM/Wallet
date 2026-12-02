using Wallet.Contracts;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using DomainEvents = Wallet.Payments.Domain.Transfers;
using IntegrationEvents = Wallet.Contracts.Transfers;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>
/// Decides which domain events leave Payments and what they look like outside. Domain events not listed here
/// stay internal. The key is the source account id, so the events of one account stay in order.
/// </summary>
internal static class PaymentsOutboxMapper
{
    public static OutboxMessage? ToOutboxMessage(IDomainEvent domainEvent) => domainEvent switch
    {
        DomainEvents.TransferRequested requested => OutboxMessage.From(
            Topics.TransfersRequested,
            requested.SourceAccountId.ToString(),
            new IntegrationEvents.TransferRequested
            {
                OccurredAt = requested.OccurredAt,
                // Every event of this transfer's saga carries its id, so the whole flow can be traced.
                CorrelationId = requested.TransferId.Value,
                TransferId = requested.TransferId.Value,
                RequestedBy = requested.RequestedBy,
                SourceAccountId = requested.SourceAccountId,
                DestinationAccountId = requested.DestinationAccountId,
                Amount = requested.Amount.Amount,
                Currency = requested.Amount.Currency.Code,
            }),
        _ => null,
    };
}
