using Wallet.Contracts;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using DomainEvents = Wallet.Ledger.Domain.Transactions;
using IntegrationEvents = Wallet.Contracts.Ledger;

namespace Wallet.Ledger.Infrastructure.Messaging;

/// <summary>
/// Decides which domain events leave the Ledger and what they look like outside. Domain events not listed here
/// stay internal. The topic and key are chosen here; the key is the account id so its events stay in order.
/// </summary>
internal static class LedgerOutboxMapper
{
    public static OutboxMessage? ToOutboxMessage(IDomainEvent domainEvent) => domainEvent switch
    {
        DomainEvents.FundsDeposited deposited => OutboxMessage.From(
            Topics.FundsDeposited,
            deposited.AccountId.Value.ToString(),
            new IntegrationEvents.FundsDeposited
            {
                OccurredAt = deposited.OccurredAt,
                // A deposit is a flow of its own, so its transaction id ties its events together.
                CorrelationId = deposited.TransactionId.Value,
                TransactionId = deposited.TransactionId.Value,
                AccountId = deposited.AccountId.Value,
                OwnerId = deposited.OwnerId,
                Amount = deposited.Amount.Amount,
                Currency = deposited.Amount.Currency.Code,
            }),
        _ => null,
    };
}
