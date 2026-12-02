using Wallet.Contracts;
using Wallet.Messaging.Outbox;
using Wallet.SharedKernel;
using AccountEvents = Wallet.Ledger.Domain.Accounts;
using IntegrationEvents = Wallet.Contracts.Ledger;
using TransactionEvents = Wallet.Ledger.Domain.Transactions;

namespace Wallet.Ledger.Infrastructure.Messaging;

/// <summary>
/// Decides which domain events leave the Ledger and what they look like outside. Domain events not listed here
/// stay internal. The topic and key are chosen here; the key is the account id so its events stay in order.
/// </summary>
internal static class LedgerOutboxMapper
{
    public static OutboxMessage? ToOutboxMessage(IDomainEvent domainEvent) => domainEvent switch
    {
        // Internal accounts (clearing, fees) have no owner and are of no interest outside the Ledger.
        AccountEvents.AccountOpened { OwnerId: not null } opened => AccountOpenedMessage(
            opened.AccountId, opened.OwnerId, opened.Type, opened.Currency, opened.OccurredAt),

        TransactionEvents.FundsDeposited deposited => OutboxMessage.From(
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

        // Holds are only placed for transfers so far, so the hold reference is the transfer id.
        AccountEvents.FundsReserved reserved => OutboxMessage.From(
            Topics.FundsReserved,
            reserved.AccountId.Value.ToString(),
            new IntegrationEvents.FundsReserved
            {
                OccurredAt = reserved.OccurredAt,
                CorrelationId = reserved.Reference,
                TransferId = reserved.Reference,
                AccountId = reserved.AccountId.Value,
                Amount = reserved.Amount.Amount,
                Currency = reserved.Amount.Currency.Code,
            }),

        TransactionEvents.TransferSettled settled => OutboxMessage.From(
            Topics.Settled,
            settled.SourceAccountId.Value.ToString(),
            new IntegrationEvents.TransferSettled
            {
                OccurredAt = settled.OccurredAt,
                CorrelationId = settled.Reference,
                TransferId = settled.Reference,
                TransactionId = settled.TransactionId.Value,
                SourceAccountId = settled.SourceAccountId.Value,
                DestinationAccountId = settled.DestinationAccountId.Value,
                Amount = settled.Amount.Amount,
                Currency = settled.Amount.Currency.Code,
            }),

        AccountEvents.HoldReleased released => OutboxMessage.From(
            Topics.Released,
            released.AccountId.Value.ToString(),
            new IntegrationEvents.HoldReleased
            {
                OccurredAt = released.OccurredAt,
                CorrelationId = released.Reference,
                TransferId = released.Reference,
                AccountId = released.AccountId.Value,
                Amount = released.Amount.Amount,
                Currency = released.Amount.Currency.Code,
            }),

        _ => null,
    };

    /// <summary>Also used by the one-time catch-up for accounts opened before this event was published.</summary>
    public static OutboxMessage AccountOpenedMessage(
        AccountEvents.AccountId accountId, string ownerId, AccountEvents.AccountType type, Currency currency, DateTimeOffset openedAt) =>
        OutboxMessage.From(
            Topics.AccountOpened,
            accountId.Value.ToString(),
            new IntegrationEvents.AccountOpened
            {
                OccurredAt = openedAt,
                // Opening an account is a flow of its own.
                CorrelationId = accountId.Value,
                AccountId = accountId.Value,
                OwnerId = ownerId,
                Type = type.ToString(),
                Currency = currency.Code,
            });
}
