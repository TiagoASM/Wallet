using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Accounts;

/// <summary>Funds blocked on an account while the operation identified by <see cref="Reference"/> is decided.</summary>
public sealed class Hold : Entity<Guid>
{
    private Hold(Guid id, Guid reference, Money amount, DateTimeOffset createdAt)
        : base(id)
    {
        Reference = reference;
        Amount = amount;
        CreatedAt = createdAt;
        Status = HoldStatus.Active;
    }

    // Used by EF Core when loading a hold from the database; it then fills every property itself.
    private Hold()
        : base(Guid.Empty)
    {
        Amount = null!;
    }

    /// <summary>The operation the hold belongs to, e.g. a transfer id.</summary>
    public Guid Reference { get; }

    public Money Amount { get; }

    public HoldStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset? ClosedAt { get; private set; }

    public bool IsActive => Status == HoldStatus.Active;

    internal static Hold Place(Guid reference, Money amount, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), reference, amount, now);

    internal void Release(DateTimeOffset now) => Close(HoldStatus.Released, now);

    internal void Consume(DateTimeOffset now) => Close(HoldStatus.Consumed, now);

    private void Close(HoldStatus status, DateTimeOffset now)
    {
        Status = status;
        ClosedAt = now;
    }
}
