using JobHuntTracker.Common.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Xunit;

namespace JobHuntTracker.Common.Tests.Web;

public sealed class ErrorExtensionsTests
{
    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void ToProblem_MapsErrorTypeToStatus(ErrorType type, int expectedStatus)
    {
        Error error = new("Test.Code", "Test message.", type);

        ProblemHttpResult problem = Assert.IsType<ProblemHttpResult>(error.ToProblem());

        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal("Test.Code", problem.ProblemDetails.Title);
        Assert.Equal("Test message.", problem.ProblemDetails.Detail);
    }

    [Fact]
    public void ToProblem_WithValidationFailures_ListsThemPerField()
    {
        Error error = new("Validation.Failed", "Invalid.", ErrorType.Validation)
        {
            ValidationFailures = new Dictionary<string, string[]> { ["Company"] = ["required"] },
        };

        ValidationProblem problem = Assert.IsType<ValidationProblem>(error.ToProblem());

        Assert.Equal(StatusCodes.Status400BadRequest, problem.StatusCode);
        Assert.Equal(["required"], problem.ProblemDetails.Errors["Company"]);
    }
}
