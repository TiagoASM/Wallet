namespace Wallet.Payments.Application.Transfers;

/// <param name="FailureReason">Error code when Status is Failed (e.g. "Account.InsufficientFunds"); otherwise null.</param>
/// <param name="FailureDescription">Human-readable explanation of the failure; otherwise null.</param>
/// <param name="FraudOutcome">Fraud's verdict (Approved, Review, Rejected) once it arrived; otherwise null.</param>
/// <param name="FraudScore">Fraud's risk score (0 to 100) once it arrived; otherwise null.</param>
public sealed record TransferDto(
    Guid Id,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Currency,
    string Status,
    string? FailureReason,
    string? FailureDescription,
    string? FraudOutcome,
    int? FraudScore,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
