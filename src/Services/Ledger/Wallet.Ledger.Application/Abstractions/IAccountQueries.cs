using Wallet.Ledger.Application.Accounts;

namespace Wallet.Ledger.Application.Abstractions;

/// <summary>Read-only projections straight from the database (no aggregates loaded).</summary>
public interface IAccountQueries
{
    Task<IReadOnlyList<AccountDto>> GetByOwnerAsync(string ownerId, CancellationToken cancellationToken);

    /// <summary>Returns null when the account does not exist or belongs to someone else.</summary>
    Task<AccountDto?> GetByIdForOwnerAsync(Guid accountId, string ownerId, CancellationToken cancellationToken);
}
