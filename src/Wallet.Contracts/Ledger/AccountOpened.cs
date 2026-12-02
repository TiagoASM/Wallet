namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.AccountOpened"/> for every account that belongs to a user (internal
/// accounts are not published). Fraud keeps its own list of account owners from it, to recognise transfers between
/// a user's own accounts. Message key: <see cref="AccountId"/>.
/// </summary>
public sealed record AccountOpened : IntegrationEvent
{
    public required Guid AccountId { get; init; }

    /// <summary>The user who owns the account (the <c>ICurrentUser</c> id).</summary>
    public required string OwnerId { get; init; }

    /// <summary>"Customer" or "Merchant".</summary>
    public required string Type { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
