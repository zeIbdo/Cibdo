using Cibdo.Api.Extensions;
using Cibdo.Domain.Common;

using Microsoft.AspNetCore.Http;

namespace Cibdo.UnitTests.Api;

public class ResultExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void ToProblem_MapsErrorTypeToStatusCode(ErrorType type, int expectedStatusCode)
    {
        var error = new Error("Test.Code", "Test description.", type);

        var problem = Result.Failure(error).ToProblem();

        Assert.Equal(expectedStatusCode, problem.StatusCode);
        Assert.Equal("Test.Code", problem.ProblemDetails.Extensions["code"]);
        Assert.Equal("Test description.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public void ToProblem_ValidationError_GroupsMessagesByField()
    {
        var error = new ValidationError(
        [
            Error.Validation("Password", "Password must contain a digit."),
            Error.Validation("Password", "Password must contain a symbol."),
            Error.Validation("Email", "'Email' is not a valid email address.")
        ]);

        var problem = Result.Failure(error).ToProblem();

        var errors = Assert.IsType<Dictionary<string, string[]>>(problem.ProblemDetails.Extensions["errors"]);
        Assert.Equal(2, errors["Password"].Length);
        Assert.Single(errors["Email"]);
    }

    [Fact]
    public void ToProblem_SuccessfulResult_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Success().ToProblem());
    }
}
