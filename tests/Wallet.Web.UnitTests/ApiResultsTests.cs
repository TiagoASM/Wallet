using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Wallet.SharedKernel;

namespace Wallet.Web.UnitTests;

public class ApiResultsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void Problem_MapsErrorTypeToStatusCode(ErrorType type, int expectedStatusCode)
    {
        var error = new Error("Account.Sample", "Sample description.", type);

        var problem = Assert.IsType<ProblemHttpResult>(ApiResults.Problem(error));

        Assert.Equal(expectedStatusCode, problem.StatusCode);
        Assert.Equal("Sample description.", problem.ProblemDetails.Detail);
        Assert.Equal("Account.Sample", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void Problem_FromFailedResult_UsesItsError()
    {
        var result = Result.Failure(Error.NotFound("Account.NotFound", "No such account."));

        var problem = Assert.IsType<ProblemHttpResult>(ApiResults.Problem(result));

        Assert.Equal(StatusCodes.Status404NotFound, problem.StatusCode);
    }

    [Fact]
    public void Problem_FromSuccessfulResult_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => ApiResults.Problem(Result.Success()));
    }
}
