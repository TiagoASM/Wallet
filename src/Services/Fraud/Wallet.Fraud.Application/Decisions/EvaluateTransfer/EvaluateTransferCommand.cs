namespace Wallet.Fraud.Application.Decisions.EvaluateTransfer;

/// <summary>Scores a requested transfer. Comes from <c>transfers.requested</c> (and later a dev-only endpoint).</summary>
public sealed record EvaluateTransferCommand(
    Guid TransferId,
    string RequestedBy,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Currency,
    DateTimeOffset RequestedAt);
