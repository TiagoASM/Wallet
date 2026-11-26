namespace Wallet.Ledger.Application.Accounts.Deposit;

/// <summary>Dev only: adds money to one of the current user's accounts, taken from the clearing account.</summary>
public sealed record DepositCommand(Guid AccountId, decimal Amount);

public sealed record DepositResult(Guid TransactionId, decimal Balance, decimal AvailableBalance);
