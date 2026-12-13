using Cibdo.Domain.Common;

using Microsoft.AspNetCore.Http.HttpResults;

namespace Cibdo.Api.Extensions;

public static class ResultExtensions
{
    public static ProblemHttpResult ToProblem(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            throw new InvalidOperationException("Cannot convert a successful result to a problem.");
        }

        var (statusCode, title) = result.Error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Bad Request"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            ErrorType.Unauthorized => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            ErrorType.Forbidden => (StatusCodes.Status403Forbidden, "Forbidden"),
            ErrorType.Unprocessable => (StatusCodes.Status422UnprocessableEntity, "Unprocessable Content"),
            _ => (StatusCodes.Status500InternalServerError, "Server Error")
        };

        var extensions = new Dictionary<string, object?> { ["code"] = result.Error.Code };

        if (result.Error is ValidationError validationError)
        {
            extensions["errors"] = validationError.Errors
                .GroupBy(error => error.Code)
                .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());
        }

        return TypedResults.Problem(
            detail: result.Error.Description,
            statusCode: statusCode,
            title: title,
            extensions: extensions);
    }
}
