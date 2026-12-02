namespace Wallet.Contracts.Transfers;

/// <summary>
/// Published by Payments on <see cref="Topics.ReleaseRequested"/> when Fraud rejected a transfer whose funds are held.
/// Ledger releases the hold, so the money is available again (compensation). Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record ReleaseRequested : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The account holding the funds; the hold's reference is <see cref="TransferId"/>.</summary>
    public required Guid SourceAccountId { get; init; }
}
