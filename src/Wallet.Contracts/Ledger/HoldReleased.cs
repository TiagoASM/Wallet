namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.Released"/> when a transfer's hold was released and the money is
/// available again; nothing moved. Payments moves the transfer to Released. Message key: <see cref="AccountId"/>.
/// </summary>
public sealed record HoldReleased : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The source account, where the hold was.</summary>
    public required Guid AccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
