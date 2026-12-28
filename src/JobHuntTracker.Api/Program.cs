using FastEndpoints;
using JobHuntTracker.Common.Decorators;
using JobHuntTracker.Modules.Applications;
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

WebApplication app = builder.Build();

app.UseFastEndpoints();

await app.RunAsync();
