namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.FundsReserved"/> when a hold was placed on the source account for a
/// transfer. Payments moves the transfer to FundsReserved. Message key: <see cref="AccountId"/>.
/// </summary>
public sealed record FundsReserved : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The source account, where the hold was placed.</summary>
    public required Guid AccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
