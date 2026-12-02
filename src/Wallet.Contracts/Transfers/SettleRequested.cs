namespace Wallet.Contracts.Transfers;

/// <summary>
/// Published by Payments on <see cref="Topics.SettleRequested"/> when a transfer has its hold and Fraud approved it.
/// Ledger moves the money (debit source, credit destination) and consumes the hold. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record SettleRequested : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
