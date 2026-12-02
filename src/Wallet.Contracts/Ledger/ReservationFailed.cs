namespace Wallet.Contracts.Ledger;

/// <summary>
/// Published by Ledger on <see cref="Topics.ReservationFailed"/> when no hold could be placed for a transfer (an
/// account does not exist or is not the requester's, different currency, not enough funds). Payments moves the
/// transfer to Failed. Message key: the source account id.
/// </summary>
public sealed record ReservationFailed : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>Stable error code, e.g. "Account.InsufficientFunds".</summary>
    public required string Reason { get; init; }

    /// <summary>Human-readable explanation, shown to the user.</summary>
    public required string Description { get; init; }
}
