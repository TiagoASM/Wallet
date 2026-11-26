namespace Wallet.SharedKernel;

public sealed record Currency
{
    public static readonly Currency Eur = new("EUR");

    private Currency(string code)
    {
        Code = code;
    }

    /// <summary>ISO 4217 alphabetic code, e.g. EUR.</summary>
    public string Code { get; }

    public static Result<Currency> Create(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant();

        if (normalized is not { Length: 3 } || !normalized.All(char.IsAsciiLetterUpper))
        {
            return MoneyErrors.InvalidCurrency;
        }

        return new Currency(normalized);
    }

    public override string ToString() => Code;
}
