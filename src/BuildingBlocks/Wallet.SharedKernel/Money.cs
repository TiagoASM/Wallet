namespace Wallet.SharedKernel;

public sealed record Money
{
    /// <summary>Matches the NUMBER(19,4) columns that store money.</summary>
    public const int MaxDecimalPlaces = 4;

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public Currency Currency { get; }

    public bool IsPositive => Amount > 0;

    public bool IsNegative => Amount < 0;

    public static Money Zero(Currency currency) => new(0m, currency);

    public static Result<Money> Create(decimal amount, Currency currency)
    {
        if (decimal.Round(amount, MaxDecimalPlaces) != amount)
        {
            return MoneyErrors.TooManyDecimalPlaces;
        }

        return new Money(amount, currency);
    }

    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount + other.Amount, Currency);
    }

    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        return new Money(Amount - other.Amount, Currency);
    }

    public bool IsLessThan(Money other)
    {
        EnsureSameCurrency(other);
        return Amount < other.Amount;
    }

    public override string ToString() => $"{Amount:0.00##} {Currency.Code}";

    // Callers check currencies and return a business error first, so reaching this is a bug, not a normal flow.
    private void EnsureSameCurrency(Money other)
    {
        if (other.Currency != Currency)
        {
            throw new InvalidOperationException($"Cannot combine {Currency.Code} with {other.Currency.Code}.");
        }
    }
}
