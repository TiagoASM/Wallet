namespace Wallet.Contracts.Transfers;

/// <summary>
/// Published by Payments on <see cref="Topics.TransfersRequested"/>. Ledger reserves the funds,
/// Fraud evaluates the risk. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record TransferRequested : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>
    /// The user who asked for the transfer. Ledger only reserves funds when the source account belongs to them,
    /// because Payments cannot check account ownership itself.
    /// </summary>
    public required string RequestedBy { get; init; }

    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
