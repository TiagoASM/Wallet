namespace Wallet.Payments.Application.Transfers;

/// <param name="FailureReason">Error code when Status is Failed (e.g. "Account.InsufficientFunds"); otherwise null.</param>
/// <param name="FailureDescription">Human-readable explanation of the failure; otherwise null.</param>
public sealed record TransferDto(
    Guid Id,
    Guid SourceAccountId,
    Guid DestinationAccountId,
    decimal Amount,
    string Currency,
    string Status,
    string? FailureReason,
    string? FailureDescription,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
