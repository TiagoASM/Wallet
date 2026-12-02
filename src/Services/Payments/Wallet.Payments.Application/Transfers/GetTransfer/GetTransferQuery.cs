namespace Wallet.Payments.Application.Transfers.GetTransfer;

/// <summary>One transfer of the current user, with its saga status.</summary>
public sealed record GetTransferQuery(Guid TransferId);
