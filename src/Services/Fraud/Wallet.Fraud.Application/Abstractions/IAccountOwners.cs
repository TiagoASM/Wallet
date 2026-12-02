namespace Wallet.Fraud.Application.Abstractions;

/// <summary>
/// Fraud's own copy of who owns each user account, built from Ledger's <c>ledger.account-opened</c> events
/// (Fraud never reads Ledger's tables). Accounts never change owner, so an entry is written once.
/// </summary>
public interface IAccountOwners
{
    /// <summary>The owner, or null when Fraud has not heard of the account (yet).</summary>
    Task<string?> GetOwnerAsync(Guid accountId, CancellationToken cancellationToken);

    void Add(Guid accountId, string ownerId);
}
