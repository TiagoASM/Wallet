using Wallet.SharedKernel;

namespace Wallet.Payments.Domain.Transfers;

public static class TransferErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Transfer.NotFound", "The transfer does not exist.");

    public static readonly Error RequesterRequired =
        Error.Validation("Transfer.RequesterRequired", "A transfer must be requested by a user.");

    public static readonly Error AccountRequired =
        Error.Validation("Transfer.AccountRequired", "Both the source and the destination account are required.");

    public static readonly Error SameAccount =
        Error.Validation("Transfer.SameAccount", "The source and destination accounts must be different.");

    public static readonly Error AmountMustBePositive =
        Error.Validation("Transfer.AmountMustBePositive", "The amount must be greater than zero.");

    public static readonly Error InvalidStatusTransition =
        Error.Conflict("Transfer.InvalidStatusTransition", "The transfer is not in a state that allows this change.");

    public static readonly Error FraudAlreadyDecided =
        Error.Conflict("Transfer.FraudAlreadyDecided", "Fraud already gave a different decision for this transfer.");

    /// <summary>Not returned by any method: the reason a Released transfer reports to the user.</summary>
    public static readonly Error FraudRejected =
        Error.Failure("Transfer.FraudRejected", "The transfer was blocked by the fraud check. No money was moved.");

    public static readonly Error FailureReasonRequired =
        Error.Validation("Transfer.FailureReasonRequired", "A failed transfer must say why it failed.");
}
