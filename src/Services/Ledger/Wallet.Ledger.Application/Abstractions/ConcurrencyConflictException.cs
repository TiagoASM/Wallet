namespace Wallet.Ledger.Application.Abstractions;

/// <summary>
/// Thrown by <see cref="IUnitOfWork"/> when an account changed between loading and saving (optimistic concurrency).
/// Handlers turn it into <see cref="LedgerErrors.ConcurrencyConflict"/> so the caller can retry.
/// </summary>
public sealed class ConcurrencyConflictException(Exception innerException)
    : Exception("The data was changed by another operation.", innerException);
