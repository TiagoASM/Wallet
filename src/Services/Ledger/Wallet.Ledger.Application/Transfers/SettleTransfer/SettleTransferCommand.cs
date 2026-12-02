namespace Wallet.Ledger.Application.Transfers.SettleTransfer;

/// <summary>
/// Moves the money held for the transfer from source to destination. Comes from <c>ledger.settle-requested</c>,
/// never from HTTP: nobody can move money by calling an API (CLAUDE.md section 2.2).
/// </summary>
public sealed record SettleTransferCommand(Guid TransferId, Guid SourceAccountId, Guid DestinationAccountId);
