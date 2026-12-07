namespace Wallet.Contracts.Transfers;

/// <summary>
/// Published by Payments on <see cref="Topics.TransfersCompleted"/> when a transfer is Settled: the money moved.
/// Notifications tells the requester. Message key: <see cref="SourceAccountId"/>.
/// </summary>
public sealed record TransferCompleted : IntegrationEvent
{
    public required Guid TransferId { get; init; }

    /// <summary>The user who asked for the transfer.</summary>
    public required string RequestedBy { get; init; }

    public required Guid SourceAccountId { get; init; }

    public required Guid DestinationAccountId { get; init; }

    public required decimal Amount { get; init; }

    /// <summary>ISO 4217 code, e.g. "EUR".</summary>
    public required string Currency { get; init; }
}
