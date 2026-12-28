using JobHuntTracker.Modules.Applications.Domain.Applications;
using Microsoft.EntityFrameworkCore;

namespace JobHuntTracker.Modules.Applications.Data;

internal sealed class ApplicationsDbContext(DbContextOptions<ApplicationsDbContext> options) : DbContext(options)
{
    public const string Schema = "applications";

    public DbSet<Application> Applications => Set<Application>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationsDbContext).Assembly);
    }
}
