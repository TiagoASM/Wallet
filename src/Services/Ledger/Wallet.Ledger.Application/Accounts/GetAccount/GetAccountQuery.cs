namespace Wallet.Ledger.Application.Accounts.GetAccount;

/// <summary>One account of the current user, with balance, held amount and available balance.</summary>
public sealed record GetAccountQuery(Guid AccountId);
