using Wallet.SharedKernel;

namespace Wallet.Payments.Domain.Transfers;

/// <summary>
/// A movement of money between two accounts, driven through the saga of CLAUDE.md section 2.2. Payments only knows
/// account ids: whether the accounts exist, belong to the requester and have the funds is decided by Ledger.
/// </summary>
public sealed class Transfer : AggregateRoot<TransferId>
{
    private Transfer(
        TransferId id, string requestedBy, Guid sourceAccountId, Guid destinationAccountId, Money amount, DateTimeOffset now)
        : base(id)
    {
        RequestedBy = requestedBy;
        SourceAccountId = sourceAccountId;
        DestinationAccountId = destinationAccountId;
        Amount = amount;
        Status = TransferStatus.Pending;
        CreatedAt = now;
        UpdatedAt = now;
    }

    // Used by EF Core when loading a transfer from the database; it then fills every property itself.
    private Transfer()
        : base(default)
    {
        RequestedBy = null!;
        Amount = null!;
    }

    /// <summary>The user (Keycloak subject) who asked for the transfer.</summary>
    public string RequestedBy { get; }

    public Guid SourceAccountId { get; }

    public Guid DestinationAccountId { get; }

    public Money Amount { get; }

    public TransferStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Stable error code of why the transfer failed, e.g. "Account.InsufficientFunds"; null unless Failed.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Human-readable explanation of <see cref="FailureReason"/>, shown to the user.</summary>
    public string? FailureDescription { get; private set; }

    public static Result<Transfer> Request(
        string requestedBy, Guid sourceAccountId, Guid destinationAccountId, Money amount, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(requestedBy))
        {
            return TransferErrors.RequesterRequired;
        }

        if (sourceAccountId == Guid.Empty || destinationAccountId == Guid.Empty)
        {
            return TransferErrors.AccountRequired;
        }

        if (sourceAccountId == destinationAccountId)
        {
            return TransferErrors.SameAccount;
        }

        if (!amount.IsPositive)
        {
            return TransferErrors.AmountMustBePositive;
        }

        var transfer = new Transfer(TransferId.New(), requestedBy, sourceAccountId, destinationAccountId, amount, now);
        transfer.Raise(new TransferRequested(
            transfer.Id, requestedBy, sourceAccountId, destinationAccountId, amount, now));

        return transfer;
    }

    /// <summary>Ledger placed the hold. Repeating it is harmless, because Kafka may deliver the answer twice.</summary>
    public Result MarkFundsReserved(DateTimeOffset now)
    {
        if (Status == TransferStatus.FundsReserved)
        {
            return Result.Success();
        }

        if (Status != TransferStatus.Pending)
        {
            return Result.Failure(TransferErrors.InvalidStatusTransition);
        }

        Status = TransferStatus.FundsReserved;
        UpdatedAt = now;
        return Result.Success();
    }

    /// <summary>
    /// Ledger could not place the hold (account missing or not the requester's, different currency, not enough
    /// funds): no money was blocked, so nothing has to be undone. Repeating it is harmless.
    /// </summary>
    public Result Fail(string reason, string description, DateTimeOffset now)
    {
        if (Status == TransferStatus.Failed)
        {
            return Result.Success();
        }

        if (Status != TransferStatus.Pending)
        {
            return Result.Failure(TransferErrors.InvalidStatusTransition);
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return Result.Failure(TransferErrors.FailureReasonRequired);
        }

        Status = TransferStatus.Failed;
        FailureReason = reason;
        FailureDescription = description;
        UpdatedAt = now;
        return Result.Success();
    }
}
