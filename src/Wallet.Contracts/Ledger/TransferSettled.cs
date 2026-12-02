namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.Settled"/> when a transfer's money moved: the source was debited, the
/// destination credited and the hold consumed. Payments moves the transfer to Settled. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record TransferSettled : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The ledger transaction that holds the two postings.</summary>
    public required Guid TransactionId { get; init; }

    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
