namespace Wallet.Contracts.Transfers;

/// <summary>
/// Published by Payments on <see cref="Topics.TransfersFailed"/> when a transfer ends without moving money: Failed
/// (Ledger could not place the hold) or Released (Fraud rejected it and the hold was given back). Notifications tells
/// the requester. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record TransferFailed : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The user who asked for the transfer.</summary>
    public required string RequestedBy { get; init; }

    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }

    /// <summary>The transfer's final status: "Failed" or "Released".</summary>
    public required string Status { get; init; }

    /// <summary>Stable error code, e.g. "Account.InsufficientFunds" or "Transfer.FraudRejected".</summary>
    public required string Reason { get; init; }

    /// <summary>Human-readable explanation, shown to the user.</summary>
    public required string Description { get; init; }
}
