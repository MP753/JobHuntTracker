using JobHuntTracker.Modules.Applications.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace JobHuntTracker.Modules.Applications.Tests;

/// <summary>Runs the real API against PostgreSQL in a temporary container.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        ApplicationsDbContext dbContext = scope.ServiceProvider.GetRequiredService<ApplicationsDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Overrides the developer's own connection string, so tests never touch the local database.
        builder.UseSetting("ConnectionStrings:Database", _postgres.GetConnectionString());
    }
}
