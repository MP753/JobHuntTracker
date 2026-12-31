using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using JobHuntTracker.Modules.Applications.Data;
using JobHuntTracker.Modules.Applications.Domain.Applications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace JobHuntTracker.Modules.Applications.Tests.Features.CreateApplication;

public sealed class CreateApplicationMcpToolTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private const string ToolName = "create_application";

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Tool_IsListedWithItsFields()
    {
        IList<McpClientTool> tools = await WithClient(async client =>
            await client.ListToolsAsync(cancellationToken: CancellationToken));

        McpClientTool tool = Assert.Single(tools);

        Assert.Equal(ToolName, tool.Name);
        Assert.Equal(
            ["company", "isB2B", "isInSerbia", "jobDescription", "position"],
            tool.JsonSchema.GetProperty("required").EnumerateArray()
                .Select(name => name.GetString()!)
                .Order(StringComparer.Ordinal));
        Assert.Equal(
            [
                "company", "conclusion", "expectedSalary", "isB2B", "isInSerbia", "jobDescription", "position",
                "salaryRange",
            ],
            tool.JsonSchema.GetProperty("properties").EnumerateObject()
                .Select(property => property.Name)
                .Order(StringComparer.Ordinal));
    }

    // Different values, so that swapping the two flags fails.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task AllFields_AreSaved(bool isB2B, bool isInSerbia)
    {
        string company = $"MCP B2B {isB2B}, Serbia {isInSerbia}";

        CallToolResult result = await Call(new Dictionary<string, object?>
        {
            ["company"] = company,
            ["position"] = ".NET Developer",
            ["jobDescription"] = "About us\n\n  - \"Quoted\" item\n  - čćžšđ",
            ["isB2B"] = isB2B,
            ["isInSerbia"] = isInSerbia,
            ["expectedSalary"] = "3500 EUR",
            ["salaryRange"] = "3000-4000 EUR",
            ["conclusion"] = "Svideli su mi se.\n\nDobar tim.",
        });

        Assert.NotEqual(true, result.IsError);
        Application saved = Assert.Single(await FindByCompany(company));
        Assert.Contains(saved.Id.ToString(), Text(result), StringComparison.Ordinal);
        Assert.Equal(".NET Developer", saved.Position);
        Assert.Equal("About us\n\n  - \"Quoted\" item\n  - čćžšđ", saved.JobDescription);
        Assert.Equal(isB2B, saved.IsB2B);
        Assert.Equal(isInSerbia, saved.IsInSerbia);
        Assert.Equal("3500 EUR", saved.ExpectedSalary);
        Assert.Equal("3000-4000 EUR", saved.SalaryRange);
        Assert.Equal("Svideli su mi se.\n\nDobar tim.", saved.Conclusion);
        Assert.Equal(ApplicationStatus.Applied, saved.Status);
    }

    [Fact]
    public async Task OptionalFields_CanBeMissing()
    {
        CallToolResult result = await Call(RequiredFields("MCP without details"));

        Assert.NotEqual(true, result.IsError);
        Application saved = Assert.Single(await FindByCompany("MCP without details"));
        Assert.Null(saved.ExpectedSalary);
        Assert.Null(saved.SalaryRange);
        Assert.Null(saved.Conclusion);
    }

    [Fact]
    public async Task InvalidFields_AreReportedByNameAndNotSaved()
    {
        Dictionary<string, object?> arguments = RequiredFields("MCP invalid");
        arguments["position"] = " ";
        arguments["conclusion"] = new string('x', Application.ConclusionMaxLength + 1);

        CallToolResult result = await Call(arguments);

        Assert.True(result.IsError);
        Assert.Equal(
            ["conclusion", "position"],
            Text(result).Split('\n').Select(line => line.Split(':')[0]).Order(StringComparer.Ordinal));
        Assert.Empty(await FindByCompany("MCP invalid"));
    }

    [Theory]
    [InlineData("company")]
    [InlineData("position")]
    [InlineData("jobDescription")]
    [InlineData("isB2B")]
    [InlineData("isInSerbia")]
    public async Task MissingRequiredField_IsReportedByNameAndNotSaved(string field)
    {
        int countBefore = await Count();
        Dictionary<string, object?> withNull = RequiredFields("MCP missing field");
        withNull[field] = null;
        Dictionary<string, object?> without = RequiredFields("MCP missing field");
        without.Remove(field);

        CallToolResult nullResult = await Call(withNull);
        CallToolResult missingResult = await Call(without);

        Assert.True(nullResult.IsError);
        Assert.StartsWith($"{field}: ", Text(nullResult), StringComparison.Ordinal);
        Assert.True(missingResult.IsError);
        Assert.StartsWith($"{field}: ", Text(missingResult), StringComparison.Ordinal);
        Assert.Equal(countBefore, await Count());
    }

    [Fact]
    public async Task UnknownArgument_IsReportedByNameAndNotSaved()
    {
        Dictionary<string, object?> arguments = RequiredFields("MCP unknown argument");
        arguments["salary_range"] = "3000 EUR";

        CallToolResult result = await Call(arguments);

        Assert.True(result.IsError);
        Assert.Equal("Unknown arguments: salary_range.", Text(result));
        Assert.Empty(await FindByCompany("MCP unknown argument"));
    }

    // Protects the local server from web pages that reach it through their own host name (DNS rebinding).
    [Theory]
    [InlineData("localhost", HttpStatusCode.OK)]
    [InlineData("127.0.0.1", HttpStatusCode.OK)]
    [InlineData("[::1]", HttpStatusCode.OK)]
    [InlineData("attacker.example", HttpStatusCode.BadRequest)]
    public async Task OnlyLocalHostNames_AreAccepted(string host, HttpStatusCode expected)
    {
        using HttpResponseMessage response = await ListTools(headers => headers.Host = host);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("http://localhost:5173", HttpStatusCode.OK)]
    [InlineData("http://127.0.0.1:5173", HttpStatusCode.OK)]
    [InlineData("http://attacker.example", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost.attacker.example", HttpStatusCode.Forbidden)]
    [InlineData("null", HttpStatusCode.Forbidden)]
    public async Task OnlyLocalWebPages_AreAccepted(string origin, HttpStatusCode expected)
    {
        using HttpResponseMessage response = await ListTools(headers => headers.Add("Origin", origin));

        Assert.Equal(expected, response.StatusCode);
    }

    private static Dictionary<string, object?> RequiredFields(string company) => new()
    {
        ["company"] = company,
        ["position"] = "Developer",
        ["jobDescription"] = "We are hiring.",
        ["isB2B"] = false,
        ["isInSerbia"] = false,
    };

    private static string Text(CallToolResult result) =>
        Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;

    private Task<CallToolResult> Call(Dictionary<string, object?> arguments) =>
        WithClient(async client =>
            await client.CallToolAsync(ToolName, arguments, cancellationToken: CancellationToken));

    private async Task<TResult> WithClient<TResult>(Func<McpClient, Task<TResult>> action)
    {
        using HttpClient httpClient = api.CreateClient();
        await using HttpClientTransport transport = new(
            new HttpClientTransportOptions { Endpoint = new Uri("http://localhost/mcp") },
            httpClient);
        await using McpClient client = await McpClient.CreateAsync(transport, cancellationToken: CancellationToken);

        return await action(client);
    }

    private async Task<HttpResponseMessage> ListTools(Action<HttpRequestHeaders> configure)
    {
        using HttpClient client = api.CreateClient();
        using HttpRequestMessage request = new(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1, method = "tools/list" }),
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        configure(request.Headers);

        return await client.SendAsync(request, CancellationToken);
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
