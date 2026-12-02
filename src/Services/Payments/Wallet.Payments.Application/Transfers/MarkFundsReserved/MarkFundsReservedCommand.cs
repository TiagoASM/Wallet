namespace Wallet.Payments.Application.Transfers.MarkFundsReserved;

/// <summary>Ledger placed the hold for the transfer. Comes from <c>ledger.funds-reserved</c>, never from HTTP.</summary>
public sealed record MarkFundsReservedCommand(Guid TransferId);
