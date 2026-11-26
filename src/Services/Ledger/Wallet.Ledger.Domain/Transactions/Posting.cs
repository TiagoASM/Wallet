using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Transactions;

/// <summary>One immutable line of a ledger transaction: a debit or a credit of a positive amount on one account.</summary>
public sealed class Posting : Entity<Guid>
{
    private Posting(Guid id, AccountId accountId, PostingDirection direction, Money amount)
        : base(id)
    {
        AccountId = accountId;
        Direction = direction;
        Amount = amount;
    }

    // Used by EF Core when loading a posting from the database; it then fills every property itself.
    private Posting()
        : base(Guid.Empty)
    {
        Amount = null!;
    }

    public AccountId AccountId { get; }

    public PostingDirection Direction { get; }

    public Money Amount { get; }

    internal static Posting Debit(AccountId accountId, Money amount) =>
        new(Guid.CreateVersion7(), accountId, PostingDirection.Debit, amount);

    internal static Posting Credit(AccountId accountId, Money amount) =>
        new(Guid.CreateVersion7(), accountId, PostingDirection.Credit, amount);
}
