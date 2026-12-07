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

    /// <summary>Fraud's verdict, once it arrived; it may arrive before or after the hold.</summary>
    public FraudOutcome? FraudOutcome { get; private set; }

    /// <summary>Fraud's risk score (0 to 100), once it arrived.</summary>
    public int? FraudScore { get; private set; }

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

    /// <summary>
    /// Ledger placed the hold. If Fraud already decided (Ledger and Fraud work in parallel, so either answer may come
    /// first), the decision is acted on now. Repeating it is harmless, because Kafka may deliver the answer twice.
    /// </summary>
    public Result MarkFundsReserved(DateTimeOffset now)
    {
        if (Status is TransferStatus.FundsReserved or TransferStatus.FraudApproved or TransferStatus.FraudReview
            or TransferStatus.FraudRejected or TransferStatus.Settled or TransferStatus.Released)
        {
            return Result.Success();
        }

        if (Status != TransferStatus.Pending)
        {
            return Result.Failure(TransferErrors.InvalidStatusTransition);
        }

        Status = TransferStatus.FundsReserved;
        UpdatedAt = now;
        ActOnFraudOutcome(now);
        return Result.Success();
    }

    /// <summary>
    /// Fraud decided. With the hold in place the transfer moves on at once: Approved asks Ledger to settle, Rejected
    /// asks Ledger to release the hold, Review waits for an analyst. Before the hold the verdict is only kept;
    /// after a failed reservation there is nothing to undo. The same verdict again is harmless.
    /// </summary>
    public Result RecordFraudDecision(FraudOutcome outcome, int score, DateTimeOffset now)
    {
        if (FraudOutcome is not null)
        {
            return FraudOutcome == outcome ? Result.Success() : Result.Failure(TransferErrors.FraudAlreadyDecided);
        }

        FraudOutcome = outcome;
        FraudScore = score;
        UpdatedAt = now;

        if (Status == TransferStatus.FundsReserved)
        {
            ActOnFraudOutcome(now);
        }

        return Result.Success();
    }

    /// <summary>Ledger moved the money. Final. Repeating it is harmless.</summary>
    public Result MarkSettled(DateTimeOffset now) =>
        MoveToFinal(from: TransferStatus.FraudApproved, to: TransferStatus.Settled, now);

    /// <summary>Ledger released the hold of a rejected transfer; no money moved. Final. Repeating it is harmless.</summary>
    public Result MarkReleased(DateTimeOffset now) =>
        MoveToFinal(from: TransferStatus.FraudRejected, to: TransferStatus.Released, now);

    private Result MoveToFinal(TransferStatus from, TransferStatus to, DateTimeOffset now)
    {
        if (Status == to)
        {
            return Result.Success();
        }

        if (Status != from)
        {
            return Result.Failure(TransferErrors.InvalidStatusTransition);
        }

        Status = to;
        UpdatedAt = now;

        if (to == TransferStatus.Settled)
        {
            Raise(new TransferCompleted(Id, RequestedBy, SourceAccountId, DestinationAccountId, Amount, now));
        }
        else
        {
            RaiseFailed(TransferErrors.FraudRejected.Code, TransferErrors.FraudRejected.Description, now);
        }

        return Result.Success();
    }

    private void RaiseFailed(string reason, string description, DateTimeOffset now) =>
        Raise(new TransferFailed(
            Id, RequestedBy, SourceAccountId, DestinationAccountId, Amount, Status, reason, description, now));

    private void ActOnFraudOutcome(DateTimeOffset now)
    {
        switch (FraudOutcome)
        {
            case Transfers.FraudOutcome.Approved:
                Status = TransferStatus.FraudApproved;
                Raise(new SettlementRequested(Id, SourceAccountId, DestinationAccountId, Amount, now));
                break;
            case Transfers.FraudOutcome.Rejected:
                Status = TransferStatus.FraudRejected;
                Raise(new ReleaseRequested(Id, SourceAccountId, now));
                break;
            case Transfers.FraudOutcome.Review:
                Status = TransferStatus.FraudReview;
                break;
        }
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
        RaiseFailed(reason, description, now);
        return Result.Success();
    }
}
