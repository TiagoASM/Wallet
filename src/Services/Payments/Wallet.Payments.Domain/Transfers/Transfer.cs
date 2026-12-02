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
}
