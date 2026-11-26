namespace Wallet.SharedKernel.UnitTests;

public class ResultTests
{
    private static readonly Error SampleError = Error.Validation("Amount.Negative", "Amount must be positive.");

    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_CarriesTheError()
    {
        var result = Result.Failure(SampleError);

        Assert.True(result.IsFailure);
        Assert.Equal(SampleError, result.Error);
    }

    [Fact]
    public void Failure_WithNoneError_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void GenericSuccess_ExposesTheValue()
    {
        Result<decimal> result = 10.50m;

        Assert.True(result.IsSuccess);
        Assert.Equal(10.50m, result.Value);
    }

    [Fact]
    public void GenericFailure_AccessingValue_Throws()
    {
        Result<decimal> result = SampleError;

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Throws<InvalidOperationException>(() => result.Value);
    }
}
