using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Domain.Applications;
using Xunit;

namespace JobHuntTracker.Modules.Applications.Tests.Domain;

public sealed class ApplicationTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_ReturnsAppliedApplicationWithTrimmedText()
    {
        Result<Application> result = Application.Create(" Contoso ", " Developer ", " We are hiring. ", false, false, Now);

        Application application = result.Value;
        Assert.NotEqual(Guid.Empty, application.Id);
        Assert.Equal("Contoso", application.Company);
        Assert.Equal("Developer", application.Position);
        Assert.Equal("We are hiring.", application.JobDescription);
        Assert.Equal(ApplicationStatus.Applied, application.Status);
        Assert.Equal(Now, application.CreatedAtUtc);
    }

    // Different values, so that swapping the two flags fails.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Create_KeepsB2BAndSerbia(bool isB2B, bool isInSerbia)
    {
        Result<Application> result = Application.Create(
            "Contoso", "Developer", "We are hiring.", isB2B, isInSerbia, Now);

        Assert.Equal(isB2B, result.Value.IsB2B);
        Assert.Equal(isInSerbia, result.Value.IsInSerbia);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutCompany_Fails(string company)
    {
        Result<Application> result = Application.Create(company, "Developer", "We are hiring.", false, false, Now);

        Assert.Equal(ApplicationErrors.CompanyRequired, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutPosition_Fails(string position)
    {
        Result<Application> result = Application.Create("Contoso", position, "We are hiring.", false, false, Now);

        Assert.Equal(ApplicationErrors.PositionRequired, result.Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutJobDescription_Fails(string jobDescription)
    {
        Result<Application> result = Application.Create("Contoso", "Developer", jobDescription, false, false, Now);

        Assert.Equal(ApplicationErrors.JobDescriptionRequired, result.Error);
    }

    [Fact]
    public void Create_WithTextAtMaxLength_Succeeds()
    {
        // Surrounding spaces are trimmed first, so they do not count towards the limit.
        Result<Application> result = Application.Create(
            $" {Text(Application.CompanyMaxLength)} ",
            $" {Text(Application.PositionMaxLength)} ",
            $" {Text(Application.JobDescriptionMaxLength)} ",
            false,
            false,
            Now);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithTooLongCompany_Fails()
    {
        Result<Application> result = Application.Create(
            Text(Application.CompanyMaxLength + 1), "Developer", "We are hiring.", false, false, Now);

        Assert.Equal(ApplicationErrors.CompanyTooLong, result.Error);
    }

    [Fact]
    public void Create_WithTooLongPosition_Fails()
    {
        Result<Application> result = Application.Create(
            "Contoso", Text(Application.PositionMaxLength + 1), "We are hiring.", false, false, Now);

        Assert.Equal(ApplicationErrors.PositionTooLong, result.Error);
    }

    [Fact]
    public void Create_WithTooLongJobDescription_Fails()
    {
        Result<Application> result = Application.Create(
            "Contoso", "Developer", Text(Application.JobDescriptionMaxLength + 1), false, false, Now);

        Assert.Equal(ApplicationErrors.JobDescriptionTooLong, result.Error);
    }

    private static string Text(int length) => new('x', length);
}
