namespace Wallet.SharedKernel;

public static class MoneyErrors
{
    public static readonly Error InvalidCurrency =
        Error.Validation("Money.InvalidCurrency", "Currency must be a three-letter ISO 4217 code.");

    public static readonly Error TooManyDecimalPlaces =
        Error.Validation("Money.TooManyDecimalPlaces", $"Amounts can have at most {Money.MaxDecimalPlaces} decimal places.");
}
