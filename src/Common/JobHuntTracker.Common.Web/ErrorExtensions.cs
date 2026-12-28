using Microsoft.AspNetCore.Http;

namespace JobHuntTracker.Common.Web;

public static class ErrorExtensions
{
    public static IResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

        if (error.ValidationFailures is not null)
        {
            return TypedResults.ValidationProblem(error.ValidationFailures, error.Message, title: error.Code);
        }

        int statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError,
        };

        return TypedResults.Problem(error.Message, statusCode: statusCode, title: error.Code);
    }
}
