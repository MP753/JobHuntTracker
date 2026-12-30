using System.Net;
using System.Net.Http.Json;
using JobHuntTracker.Modules.Applications.Data;
using JobHuntTracker.Modules.Applications.Domain.Applications;
using JobHuntTracker.Modules.Applications.Features.CreateApplication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace JobHuntTracker.Modules.Applications.Tests.Features.CreateApplication;

public sealed class CreateApplicationTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ValidApplication_IsSavedAsApplied()
    {
        CreateApplicationCommand command = new("Contoso", ".NET Developer", "We are hiring.\nJoin us! čćžšđ", false, false);
        DateTime before = DateTime.UtcNow;

        using HttpResponseMessage response = await Post(command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Guid id = await response.Content.ReadFromJsonAsync<Guid>(CancellationToken);
        Assert.Equal($"/api/applications/{id}", response.Headers.Location?.OriginalString);

        Application saved = Assert.Single(await FindByCompany(command.Company));
        Assert.Equal(id, saved.Id);
        Assert.Equal(command.Position, saved.Position);
        Assert.Equal(command.JobDescription, saved.JobDescription);
        Assert.Equal(ApplicationStatus.Applied, saved.Status);
        Assert.InRange(saved.CreatedAtUtc, before.AddSeconds(-1), DateTime.UtcNow.AddSeconds(1));
    }

    // Different values, so that swapping the two flags fails.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task B2BAndSerbia_AreSaved(bool isB2B, bool isInSerbia)
    {
        string company = $"B2B {isB2B}, Serbia {isInSerbia}";

        // Raw JSON names, because they are part of the API.
        using HttpResponseMessage response = await Post(new
        {
            company,
            position = "Developer",
            jobDescription = "We are hiring.",
            isB2B,
            isInSerbia,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany(company));
        Assert.Equal(isB2B, saved.IsB2B);
        Assert.Equal(isInSerbia, saved.IsInSerbia);
    }

    [Fact]
    public async Task B2BAndSerbia_AreRequired()
    {
        using HttpResponseMessage response = await Post(new
        {
            company = "No flags",
            position = "Developer",
            jobDescription = "We are hiring.",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["isB2B", "isInSerbia"], await InvalidFields(response));
        Assert.Empty(await FindByCompany("No flags"));
    }

    [Fact]
    public async Task OptionalDetails_AreSaved()
    {
        // Raw JSON names, because they are part of the API.
        using HttpResponseMessage response = await Post(new
        {
            company = "With details",
            position = "Developer",
            jobDescription = "We are hiring.",
            isB2B = true,
            isInSerbia = false,
            expectedSalary = "3500 EUR",
            salaryRange = "3000-4000 EUR",
            conclusion = "Svideli su mi se.\n\nDobar tim, čćžšđ",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany("With details"));
        Assert.Equal("3500 EUR", saved.ExpectedSalary);
        Assert.Equal("3000-4000 EUR", saved.SalaryRange);
        Assert.Equal("Svideli su mi se.\n\nDobar tim, čćžšđ", saved.Conclusion);
    }

    [Fact]
    public async Task OptionalDetails_CanBeMissing()
    {
        using HttpResponseMessage response = await Post(
            new CreateApplicationCommand("Without details", "Developer", "We are hiring.", false, false));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany("Without details"));
        Assert.Null(saved.ExpectedSalary);
        Assert.Null(saved.SalaryRange);
        Assert.Null(saved.Conclusion);
    }

    [Fact]
    public async Task LongestAllowedOptionalDetails_AreSavedWithoutSurroundingWhitespace()
    {
        string expectedSalary = Text(Application.ExpectedSalaryMaxLength);
        string salaryRange = Text(Application.SalaryRangeMaxLength);
        string conclusion = Text(Application.ConclusionMaxLength);
        CreateApplicationCommand command = new("Longest details", "Developer", "We are hiring.", false, false)
        {
            ExpectedSalary = $" {expectedSalary} ",
            SalaryRange = $" {salaryRange} ",
            Conclusion = $" {conclusion}\n\n",
        };

        using HttpResponseMessage response = await Post(command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany(command.Company));
        Assert.Equal(expectedSalary, saved.ExpectedSalary);
        Assert.Equal(salaryRange, saved.SalaryRange);
        Assert.Equal(conclusion, saved.Conclusion);
    }

    [Fact]
    public async Task InvalidOptionalDetails_AreRejectedPerField()
    {
        CreateApplicationCommand valid = new("Invalid details", "Developer", "We are hiring.", false, false);

        using HttpResponseMessage tooLong = await Post(valid with
        {
            ExpectedSalary = Text(Application.ExpectedSalaryMaxLength + 1),
            SalaryRange = Text(Application.SalaryRangeMaxLength + 1),
            Conclusion = Text(Application.ConclusionMaxLength + 1),
        });
        using HttpResponseMessage nullCharacters = await Post(valid with
        {
            ExpectedSalary = "a\0b",
            SalaryRange = "a\0b",
            Conclusion = "a\0b",
        });

        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Equal(["conclusion", "expectedSalary", "salaryRange"], await InvalidFields(tooLong));
        Assert.Equal(HttpStatusCode.BadRequest, nullCharacters.StatusCode);
        Assert.Equal(["conclusion", "expectedSalary", "salaryRange"], await InvalidFields(nullCharacters));
        Assert.Empty(await FindByCompany(valid.Company));
    }

    [Fact]
    public async Task EmptyFields_AreRejectedPerField()
    {
        int countBefore = await Count();

        using HttpResponseMessage response = await Post(new CreateApplicationCommand("", " ", "", false, false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["company", "jobDescription", "position"], await InvalidFields(response));
        Assert.Equal(countBefore, await Count());
    }

    [Fact]
    public async Task MissingFields_AreRejectedPerField()
    {
        using HttpResponseMessage response = await Post(new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(
            ["company", "isB2B", "isInSerbia", "jobDescription", "position"],
            await InvalidFields(response));
    }

    [Fact]
    public async Task TooLongFields_AreRejectedPerField()
    {
        int countBefore = await Count();

        using HttpResponseMessage response = await Post(new CreateApplicationCommand(
            Text(Application.CompanyMaxLength + 1),
            Text(Application.PositionMaxLength + 1),
            Text(Application.JobDescriptionMaxLength + 1),
            false,
            false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["company", "jobDescription", "position"], await InvalidFields(response));
        Assert.Equal(countBefore, await Count());
    }

    [Fact]
    public async Task LongestAllowedJobDescription_IsSaved()
    {
        CreateApplicationCommand command = new(
            "Longest ad",
            "Developer",
            Text(Application.JobDescriptionMaxLength),
            false,
            false);

        using HttpResponseMessage response = await Post(command);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany(command.Company));
        Assert.Equal(command.JobDescription, saved.JobDescription);
    }

    [Fact]
    public async Task SurroundingWhitespace_DoesNotCountTowardsTheLimit()
    {
        string company = new('p', Application.CompanyMaxLength);
        string position = Text(Application.PositionMaxLength);
        string jobDescription = Text(Application.JobDescriptionMaxLength);

        using HttpResponseMessage response = await Post(
            new CreateApplicationCommand($" {company} ", $" {position} ", $"{jobDescription}\n\n\n", false, false));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Application saved = Assert.Single(await FindByCompany(company));
        Assert.Equal(position, saved.Position);
        Assert.Equal(jobDescription, saved.JobDescription);
    }

    [Fact]
    public async Task NullCharacters_AreRejectedPerField()
    {
        // PostgreSQL cannot store them in a text column.
        using HttpResponseMessage response = await Post(new CreateApplicationCommand("a\0b", "a\0b", "a\0b", false, false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["company", "jobDescription", "position"], await InvalidFields(response));
    }

    [Fact]
    public async Task QueryString_DoesNotOverrideTheBody()
    {
        using HttpResponseMessage response = await Post(
            new CreateApplicationCommand("From body", "Developer", "We are hiring.", false, false),
            "?company=From%20query");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Single(await FindByCompany("From body"));
        Assert.Empty(await FindByCompany("From query"));
    }

    private static string Text(int length) => new('x', length);

    private static async Task<IEnumerable<string>> InvalidFields(HttpResponseMessage response)
    {
        ValidationProblemDetails? problem =
            await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(CancellationToken);

        return problem!.Errors.Keys.Order(StringComparer.Ordinal);
    }

    private async Task<HttpResponseMessage> Post<TBody>(TBody body, string queryString = "")
    {
        using HttpClient client = api.CreateClient();

        return await client.PostAsJsonAsync($"/api/applications{queryString}", body, CancellationToken);
    }

    private async Task<List<Application>> FindByCompany(string company)
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        ApplicationsDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationsDbContext>();

        return await dbContext.Applications
            .AsNoTracking()
            .Where(application => application.Company == company)
            .ToListAsync(CancellationToken);
    }

    private async Task<int> Count()
    {
        await using AsyncServiceScope scope = api.Services.CreateAsyncScope();
        ApplicationsDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationsDbContext>();

        return await dbContext.Applications.CountAsync(CancellationToken);
    }
}
