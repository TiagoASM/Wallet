namespace Wallet.Ledger.Application.Transfers.ReleaseHold;

/// <summary>
/// Gives back the money held for a transfer that will not happen (compensation). Comes from
/// <c>ledger.release-requested</c>, never from HTTP.
/// </summary>
public sealed record ReleaseHoldCommand(Guid TransferId, Guid SourceAccountId);
