namespace Wallet.SharedKernel.UnitTests;

public class MoneyTests
{
    [Theory]
    [InlineData("EUR", "EUR")]
    [InlineData(" usd ", "USD")]
    public void Currency_ValidCode_IsNormalized(string input, string expected)
    {
        var result = Currency.Create(input);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("E1R")]
    public void Currency_InvalidCode_Fails(string? input)
    {
        Assert.Equal(MoneyErrors.InvalidCurrency, Currency.Create(input).Error);
    }

    [Fact]
    public void Create_WithFourDecimalPlaces_Succeeds()
    {
        var result = Money.Create(12.3456m, Currency.Eur);

        Assert.True(result.IsSuccess);
        Assert.Equal(12.3456m, result.Value.Amount);
    }

    [Fact]
    public void Create_WithMoreThanFourDecimalPlaces_Fails()
    {
        Assert.Equal(MoneyErrors.TooManyDecimalPlaces, Money.Create(0.00001m, Currency.Eur).Error);
    }

    [Fact]
    public void AddAndSubtract_SameCurrency_AreExact()
    {
        var a = Money.Create(0.1m, Currency.Eur).Value;
        var b = Money.Create(0.2m, Currency.Eur).Value;

        Assert.Equal(Money.Create(0.3m, Currency.Eur).Value, a.Add(b));
        Assert.Equal(Money.Create(-0.1m, Currency.Eur).Value, a.Subtract(b));
    }

    [Fact]
    public void Equality_IgnoresTrailingZeros()
    {
        Assert.Equal(Money.Create(10m, Currency.Eur).Value, Money.Create(10.00m, Currency.Eur).Value);
    }

    [Fact]
    public void Add_DifferentCurrencies_Throws()
    {
        var euros = Money.Create(1m, Currency.Eur).Value;
        var dollars = Money.Create(1m, Currency.Create("USD").Value).Value;

        Assert.Throws<InvalidOperationException>(() => euros.Add(dollars));
    }
}
