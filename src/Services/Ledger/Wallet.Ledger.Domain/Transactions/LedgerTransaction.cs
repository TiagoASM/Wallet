using Wallet.Ledger.Domain.Accounts;
using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Transactions;

/// <summary>
/// A balanced, immutable set of postings. Once created it is never changed: corrections are new transactions.
/// Creating one also applies its postings to the accounts involved.
/// </summary>
public sealed class LedgerTransaction : AggregateRoot<LedgerTransactionId>
{
    private readonly List<Posting> _postings;

    private LedgerTransaction(
        LedgerTransactionId id,
        LedgerTransactionType type,
        Guid? reference,
        DateTimeOffset occurredAt,
        List<Posting> postings)
        : base(id)
    {
        Type = type;
        Reference = reference;
        OccurredAt = occurredAt;
        _postings = postings;
    }

    // Used by EF Core when loading a transaction from the database; it then fills every property itself.
    private LedgerTransaction()
        : base(default)
    {
        _postings = [];
    }

    public LedgerTransactionType Type { get; }

    /// <summary>The operation that caused the transaction, e.g. a transfer id. Null for deposits.</summary>
    public Guid? Reference { get; }

    public DateTimeOffset OccurredAt { get; }

    public IReadOnlyCollection<Posting> Postings => _postings.AsReadOnly();

    /// <summary>Dev only: money enters the system from the clearing account, so the ledger stays balanced.</summary>
    public static Result<LedgerTransaction> Deposit(Account clearing, Account destination, Money amount, DateTimeOffset now)
    {
        if (clearing.Type != AccountType.Clearing)
        {
            return LedgerTransactionErrors.NotAClearingAccount;
        }

        if (destination.Type != AccountType.Customer)
        {
            return LedgerTransactionErrors.DepositOnlyToCustomers;
        }

        if (clearing.Currency != destination.Currency)
        {
            return LedgerTransactionErrors.CurrencyMismatch;
        }

        var amountCheck = destination.EnsureValidAmount(amount);
        if (amountCheck.IsFailure)
        {
            return amountCheck.Error;
        }

        var postingResult = Post(
            LedgerTransactionType.Deposit,
            reference: null,
            now,
            [Posting.Debit(clearing.Id, amount), Posting.Credit(destination.Id, amount)],
            [clearing, destination]);

        if (postingResult.IsFailure)
        {
            return postingResult;
        }

        var transaction = postingResult.Value;
        // Customer accounts always have an owner (enforced by Account.Open), and only customers receive deposits.
        transaction.Raise(new FundsDeposited(transaction.Id, destination.Id, destination.OwnerId!, amount, now));

        return transaction;
    }

    /// <summary>Moves the money held for <paramref name="reference"/> from source to destination, consuming the hold.</summary>
    public static Result<LedgerTransaction> Settle(Account source, Account destination, Guid reference, DateTimeOffset now)
    {
        if (source.Id == destination.Id)
        {
            return LedgerTransactionErrors.SameAccount;
        }

        if (source.Currency != destination.Currency)
        {
            return LedgerTransactionErrors.CurrencyMismatch;
        }

        var holdResult = source.FindActiveHold(reference);
        if (holdResult.IsFailure)
        {
            return holdResult.Error;
        }

        var hold = holdResult.Value;

        // Consuming the hold first keeps the available balance unchanged when the debit is applied.
        hold.Consume(now);

        var postingResult = Post(
            LedgerTransactionType.Settlement,
            reference,
            now,
            [Posting.Debit(source.Id, hold.Amount), Posting.Credit(destination.Id, hold.Amount)],
            [source, destination]);

        if (postingResult.IsFailure)
        {
            return postingResult;
        }

        var transaction = postingResult.Value;
        transaction.Raise(new TransferSettled(transaction.Id, reference, source.Id, destination.Id, hold.Amount, now));

        return transaction;
    }

    private static Result<LedgerTransaction> Post(
        LedgerTransactionType type,
        Guid? reference,
        DateTimeOffset now,
        List<Posting> postings,
        IReadOnlyCollection<Account> accounts)
    {
        if (!IsBalanced(postings))
        {
            return LedgerTransactionErrors.Unbalanced;
        }

        foreach (var posting in postings)
        {
            accounts.Single(account => account.Id == posting.AccountId).Apply(posting);
        }

        return new LedgerTransaction(LedgerTransactionId.New(), type, reference, now, postings);
    }

    private static bool IsBalanced(IReadOnlyCollection<Posting> postings)
    {
        var debits = postings.Where(posting => posting.Direction == PostingDirection.Debit).Sum(posting => posting.Amount.Amount);
        var credits = postings.Where(posting => posting.Direction == PostingDirection.Credit).Sum(posting => posting.Amount.Amount);

        return postings.Count > 0
            && debits == credits
            && postings.All(posting => posting.Amount.IsPositive)
            && postings.Select(posting => posting.Amount.Currency).Distinct().Count() == 1;
    }
}
