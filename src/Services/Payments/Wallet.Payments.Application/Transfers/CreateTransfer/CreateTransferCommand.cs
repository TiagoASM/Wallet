namespace Wallet.Payments.Application.Transfers.CreateTransfer;

/// <summary>Asks to move money from one of the current user's accounts. Currency defaults to EUR.</summary>
public sealed record CreateTransferCommand(Guid SourceAccountId, Guid DestinationAccountId, decimal Amount, string? Currency);
