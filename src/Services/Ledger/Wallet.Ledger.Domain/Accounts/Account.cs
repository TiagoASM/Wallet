using Wallet.Ledger.Domain.Transactions;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Accounts;

public sealed class Account : AggregateRoot<AccountId>
{
    private readonly List<Hold> _holds = [];

    private Account(AccountId id, AccountType type, string? ownerId, Currency currency, DateTimeOffset openedAt)
        : base(id)
    {
        Type = type;
        OwnerId = ownerId;
        Currency = currency;
        OpenedAt = openedAt;
        Balance = Money.Zero(currency);
    }

    // Used by EF Core when loading an account from the database; it then fills every property itself.
    private Account()
        : base(default)
    {
        Currency = null!;
        Balance = null!;
    }

    public AccountType Type { get; }

    /// <summary>The user (Keycloak subject) who owns the account; null for internal accounts.</summary>
    public string? OwnerId { get; }

    public Currency Currency { get; }

    public DateTimeOffset OpenedAt { get; }

    /// <summary>Projection of the postings (credits minus debits). Always rebuildable from the ledger.</summary>
    public Money Balance { get; private set; }

    public IReadOnlyCollection<Hold> Holds => _holds.AsReadOnly();

    public Money HeldAmount => _holds
        .Where(hold => hold.IsActive)
        .Aggregate(Money.Zero(Currency), (total, hold) => total.Add(hold.Amount));

    public Money AvailableBalance => Balance.Subtract(HeldAmount);

    /// <summary>Only the clearing account may go negative: it is where deposited money comes from.</summary>
    public bool AllowsNegativeBalance => Type == AccountType.Clearing;

    public static Result<Account> Open(AccountType type, string? ownerId, Currency currency, DateTimeOffset now)
    {
        var isSystemAccount = type is AccountType.Clearing or AccountType.Fees;

        if (!isSystemAccount && string.IsNullOrWhiteSpace(ownerId))
        {
            return AccountErrors.OwnerRequired;
        }

        if (isSystemAccount && ownerId is not null)
        {
            return AccountErrors.SystemAccountCannotHaveOwner;
        }

        var account = new Account(AccountId.New(), type, ownerId, currency, now);
        account.Raise(new AccountOpened(account.Id, type, ownerId, currency, now));

        return account;
    }

    public Result PlaceHold(Guid reference, Money amount, DateTimeOffset now)
    {
        var amountCheck = EnsureValidAmount(amount);
        if (amountCheck.IsFailure)
        {
            return amountCheck;
        }

        if (_holds.Any(hold => hold.Reference == reference))
        {
            return Result.Failure(AccountErrors.HoldAlreadyExists);
        }

        if (!AllowsNegativeBalance && AvailableBalance.IsLessThan(amount))
        {
            return Result.Failure(AccountErrors.InsufficientFunds);
        }

        _holds.Add(Hold.Place(reference, amount, now));
        Raise(new FundsReserved(Id, reference, amount, now));

        return Result.Success();
    }

    public Result ReleaseHold(Guid reference, DateTimeOffset now)
    {
        var holdResult = FindActiveHold(reference);
        if (holdResult.IsFailure)
        {
            return Result.Failure(holdResult.Error);
        }

        var hold = holdResult.Value;
        hold.Release(now);
        Raise(new HoldReleased(Id, reference, hold.Amount, now));

        return Result.Success();
    }

    internal Result<Hold> FindActiveHold(Guid reference)
    {
        var hold = _holds.SingleOrDefault(candidate => candidate.Reference == reference);

        if (hold is null)
        {
            return AccountErrors.HoldNotFound;
        }

        return hold.IsActive ? hold : AccountErrors.HoldNotActive;
    }

    internal Result EnsureValidAmount(Money amount)
    {
        if (amount.Currency != Currency)
        {
            return Result.Failure(AccountErrors.CurrencyMismatch);
        }

        return amount.IsPositive ? Result.Success() : Result.Failure(AccountErrors.AmountMustBePositive);
    }

    internal void Apply(Posting posting)
    {
        Balance = posting.Direction == PostingDirection.Credit
            ? Balance.Add(posting.Amount)
            : Balance.Subtract(posting.Amount);

        // LedgerTransaction checks funds before posting, so reaching this means that check has a bug.
        if (!AllowsNegativeBalance && AvailableBalance.IsNegative)
        {
            throw new InvalidOperationException($"Posting would leave account {Id} with a negative available balance.");
        }
    }
}
