using Wallet.SharedKernel;

namespace Wallet.Ledger.Domain.Accounts;

public static class AccountErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Account.NotFound", "The account does not exist.");

    public static readonly Error OwnerRequired =
        Error.Validation("Account.OwnerRequired", "Customer and merchant accounts must have an owner.");

    public static readonly Error SystemAccountCannotHaveOwner =
        Error.Validation("Account.SystemAccountCannotHaveOwner", "Clearing and fee accounts do not belong to a user.");

    public static readonly Error AmountMustBePositive =
        Error.Validation("Account.AmountMustBePositive", "The amount must be greater than zero.");

    public static readonly Error CurrencyMismatch =
        Error.Validation("Account.CurrencyMismatch", "The amount is in a different currency from the account.");

    public static readonly Error InsufficientFunds =
        Error.Conflict("Account.InsufficientFunds", "The available balance is not enough for this operation.");

    public static readonly Error HoldAlreadyExists =
        Error.Conflict("Account.HoldAlreadyExists", "A hold with this reference already exists on the account.");

    public static readonly Error HoldNotFound =
        Error.NotFound("Account.HoldNotFound", "There is no hold with this reference on the account.");

    public static readonly Error HoldNotActive =
        Error.Conflict("Account.HoldNotActive", "The hold was already released or consumed.");
}
