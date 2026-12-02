using Wallet.SharedKernel;

namespace Wallet.Payments.Domain.Transfers;

public sealed record TransferRequested(
    TransferId TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;
