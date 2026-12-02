namespace Wallet.Ledger.Application.Transfers.ReserveFunds;

/// <summary>
/// Blocks the transfer amount on the source account until the transfer is settled or released. Comes from the
/// <c>transfers.requested</c> event, never from HTTP, so <paramref name="RequestedBy"/> is the user who asked Payments.
/// </summary>
public sealed record ReserveFundsCommand(
    Guid TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Currency);
