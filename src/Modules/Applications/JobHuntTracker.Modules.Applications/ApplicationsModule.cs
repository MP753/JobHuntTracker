using FluentValidation;
using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Data;
using JobHuntTracker.Modules.Applications.Features.CreateApplication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace JobHuntTracker.Modules.Applications;

public static class ApplicationsModule
{
    public static IServiceCollection AddApplicationsModule(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationsDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<NpgsqlDataSource>(),
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", ApplicationsDbContext.Schema)));

        services.Scan(scan => scan
            .FromAssembliesOf(typeof(ApplicationsModule))
            .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        services.AddValidatorsFromAssembly(typeof(ApplicationsModule).Assembly, includeInternalTypes: true);

        return services;
    }

    public static IMcpServerBuilder AddApplicationsMcpTools(this IMcpServerBuilder builder) =>
        builder.WithTools<CreateApplicationMcpTool>();
}
