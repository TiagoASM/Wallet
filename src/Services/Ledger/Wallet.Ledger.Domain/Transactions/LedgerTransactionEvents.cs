using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Transactions;

public sealed record FundsDeposited(
    LedgerTransactionId TransactionId,
    AccountId AccountId,
    string OwnerId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record TransferSettled(
    LedgerTransactionId TransactionId,
    Guid Reference,
    AccountId SourceAccountId,
    AccountId DestinationAccountId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;
