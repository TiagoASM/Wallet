namespace Wallet.Payments.Application.Transfers.FailTransfer;

/// <summary>Ledger refused the transfer. Comes from <c>ledger.reservation-failed</c>, never from HTTP.</summary>
public sealed record FailTransferCommand(Guid TransferId, string Reason, string Description);
