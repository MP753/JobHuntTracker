using FastEndpoints;
using JobHuntTracker.Api.Mcp;
using JobHuntTracker.Common.Decorators;
using JobHuntTracker.Modules.Applications;
using Microsoft.AspNetCore.HostFiltering;
using Npgsql;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Connection string 'Database' is missing. See README.md.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddApplicationsModule();

// After all modules, so that every handler is decorated.
builder.Services.AddCommandHandlerDecorators();

builder.Services.AddFastEndpoints();

builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithRequestFilters(filters => filters.AddCallToolFilter(UnknownArgumentFilter.Create))
    .AddApplicationsMcpTools();

// The API has no authentication. This stops web pages from reaching it through their own host name (DNS
// rebinding). It is in code, because a missing settings file would silently allow every host.
builder.Services.Configure<HostFilteringOptions>(options =>
    options.AllowedHosts = ["localhost", "127.0.0.1", "[::1]"]);

WebApplication app = builder.Build();

app.UseWhen(
    context => context.Request.Path.StartsWithSegments("/mcp"),
    mcp => mcp.Use(LocalOriginMiddleware.Invoke));

app.UseFastEndpoints();
app.MapMcp("/mcp");

await app.RunAsync();
