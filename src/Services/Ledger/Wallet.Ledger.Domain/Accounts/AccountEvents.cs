using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Accounts;

public sealed record AccountOpened(AccountId AccountId, AccountType Type, string? OwnerId, Currency Currency, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record FundsReserved(AccountId AccountId, Guid Reference, Money Amount, DateTimeOffset OccurredAt) : IDomainEvent;

public sealed record HoldReleased(AccountId AccountId, Guid Reference, Money Amount, DateTimeOffset OccurredAt) : IDomainEvent;
