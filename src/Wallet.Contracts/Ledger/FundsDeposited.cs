namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.FundsDeposited"/> after a (dev) deposit. Notifications will alert the owner.
/// Message key: <see cref="AccountId"/>.
/// </summary>
public sealed record FundsDeposited : IntegrationEvent
{
    public required Guid TransactionId { get; init; }

    public required Guid AccountId { get; init; }

    /// <summary>The user who owns the account (the <c>ICurrentUser</c> id).</summary>
    public required string OwnerId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
