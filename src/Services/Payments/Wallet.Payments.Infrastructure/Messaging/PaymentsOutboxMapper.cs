using Wallet.Contracts;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using DomainEvents = Wallet.Payments.Domain.Transfers;
using IntegrationEvents = Wallet.Contracts.Transfers;

namespace Wallet.Payments.Infrastructure.Messaging;

/// <summary>
/// Decides which domain events leave Payments and what they look like outside. Domain events not listed here
/// stay internal. The key is the source account id, so the events of one account stay in order. Every event of a
/// transfer's saga uses the transfer id as correlation id, so the whole flow can be traced.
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
                CorrelationId = requested.TransferId.Value,
                TransferId = requested.TransferId.Value,
                RequestedBy = requested.RequestedBy,
                SourceAccountId = requested.SourceAccountId,
                DestinationAccountId = requested.DestinationAccountId,
                Amount = requested.Amount.Amount,
                Currency = requested.Amount.Currency.Code,
            }),

        DomainEvents.SettlementRequested settle => OutboxMessage.From(
            Topics.SettleRequested,
            settle.SourceAccountId.ToString(),
            new IntegrationEvents.SettleRequested
            {
                OccurredAt = settle.OccurredAt,
                CorrelationId = settle.TransferId.Value,
                TransferId = settle.TransferId.Value,
                SourceAccountId = settle.SourceAccountId,
                DestinationAccountId = settle.DestinationAccountId,
                Amount = settle.Amount.Amount,
                Currency = settle.Amount.Currency.Code,
            }),

        DomainEvents.ReleaseRequested release => OutboxMessage.From(
            Topics.ReleaseRequested,
            release.SourceAccountId.ToString(),
            new IntegrationEvents.ReleaseRequested
            {
                OccurredAt = release.OccurredAt,
                CorrelationId = release.TransferId.Value,
                TransferId = release.TransferId.Value,
                SourceAccountId = release.SourceAccountId,
            }),

        DomainEvents.TransferCompleted completed => OutboxMessage.From(
            Topics.TransfersCompleted,
            completed.SourceAccountId.ToString(),
            new IntegrationEvents.TransferCompleted
            {
                OccurredAt = completed.OccurredAt,
                CorrelationId = completed.TransferId.Value,
                TransferId = completed.TransferId.Value,
                RequestedBy = completed.RequestedBy,
                SourceAccountId = completed.SourceAccountId,
                DestinationAccountId = completed.DestinationAccountId,
                Amount = completed.Amount.Amount,
                Currency = completed.Amount.Currency.Code,
            }),

        DomainEvents.TransferFailed failed => OutboxMessage.From(
            Topics.TransfersFailed,
            failed.SourceAccountId.ToString(),
            new IntegrationEvents.TransferFailed
            {
                OccurredAt = failed.OccurredAt,
                CorrelationId = failed.TransferId.Value,
                TransferId = failed.TransferId.Value,
                RequestedBy = failed.RequestedBy,
                SourceAccountId = failed.SourceAccountId,
                DestinationAccountId = failed.DestinationAccountId,
                Amount = failed.Amount.Amount,
                Currency = failed.Amount.Currency.Code,
                Status = failed.Status.ToString(),
                Reason = failed.Reason,
                Description = failed.Description,
            }),

        _ => null,
    };
}
