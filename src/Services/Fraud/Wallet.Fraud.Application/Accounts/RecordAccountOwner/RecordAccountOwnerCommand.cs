namespace Wallet.Fraud.Application.Accounts.RecordAccountOwner;

/// <summary>Ledger opened an account for a user. Comes from <c>ledger.account-opened</c>, never from HTTP.</summary>
public sealed record RecordAccountOwnerCommand(Guid AccountId, string OwnerId);
