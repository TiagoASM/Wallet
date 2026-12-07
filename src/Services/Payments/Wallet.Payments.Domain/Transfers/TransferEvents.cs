using Wallet.SharedKernel;

namespace Wallet.Payments.Domain.Transfers;

public sealed record TransferRequested(
    TransferId TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Funds are held and fraud approved: Ledger must move the money.</summary>
public sealed record SettlementRequested(
    TransferId TransferId,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>Funds are held but fraud rejected: Ledger must give the held money back (compensation).</summary>
public sealed record ReleaseRequested(
    TransferId TransferId,
    Guid SourceAccountId,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>The transfer reached Settled: the money moved. Raised once.</summary>
public sealed record TransferCompleted(
    TransferId TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;

/// <summary>The transfer ended without moving money (<see cref="TransferStatus.Failed"/> or <see cref="TransferStatus.Released"/>). Raised once.</summary>
public sealed record TransferFailed(
    TransferId TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Money Amount,
    TransferStatus Status,
    string Reason,
    string Description,
    DateTimeOffset OccurredAt) : IDomainEvent;
