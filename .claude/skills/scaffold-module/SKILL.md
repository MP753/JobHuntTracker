---
name: scaffold-module
description: >-
  Creates a new module (bounded context) under src/Modules with its Contracts project, domain,
  features, DbContext with its own PostgreSQL schema, and registration. Use when adding a new module,
  not when adding a feature to an existing one.
---

# Scaffold a module

`CLAUDE.md` holds the rules. A new module always starts with a plan the user approves.

## 1. Propose a plan and wait for approval

Keep it short and cover:

- the module's name, what it is responsible for, and what it is not
- its aggregates and the main rule each one protects
- its PostgreSQL schema name, in `snake_case`
- what other modules need from it, if anything
- packages to add. EF Core, `Npgsql.EntityFrameworkCore.PostgreSQL` and Dapper are needed by the
  first module; check `Directory.Packages.props` for what is already there.
- for the first module, the missing foundations: API host, shared types (`Result`, `Error`, handler
  interfaces), decorators and test project. Propose these as separate steps before the module.

Question the split itself: if two modules would change together or share tables, they are probably
one module.

## 2. Create the projects

    src/Modules/<Module>/
      JobHuntTracker.Modules.<Module>/
        Domain/<Aggregate>/
        Features/
        Data/
          <Module>DbContext.cs
        <Module>Module.cs
      JobHuntTracker.Modules.<Module>.Contracts/

- Other modules may reference only the `.Contracts` project, so the compiler guards the boundary.
- `Contracts` holds plain records and interfaces, with no reference to the module or to EF Core,
  Dapper or FastEndpoints. Add types only when another module needs them.
- Keep types `internal` unless something outside the project uses them.
- The module is a class library (`Microsoft.NET.Sdk`) with a `FrameworkReference` to
  `Microsoft.AspNetCore.App`.
- Add both projects to `JobHuntTracker.slnx`. Keep the `.csproj` files minimal: versions and shared
  settings live in the `Directory.*.props` files.

## 3. DbContext

```csharp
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
```

Put one `IEntityTypeConfiguration<T>` per entity in `Data/`. Map table and column names explicitly to
`snake_case`, since Dapper queries use those names, and set string lengths.

Add the first migration, then review it. EF Core generates a block-scoped namespace, which fails our
build, so format the migration before building:

    dotnet ef migrations add <Name> --project <module project> --startup-project src/JobHuntTracker.Api --context <Module>DbContext --output-dir Data/Migrations
    dotnet format style <module .csproj> --diagnostics IDE0161 --severity error --include <module project>/Data/Migrations/

## 4. Registration

```csharp
using FluentValidation;
using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Data;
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
                .WithScopedLifetime()
            .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)), publicOnly: false)
                .AsImplementedInterfaces()
                .WithScopedLifetime());

        services.AddValidatorsFromAssembly(typeof(ApplicationsModule).Assembly, includeInternalTypes: true);

        return services;
    }
}
```

- `publicOnly: false` and `includeInternalTypes: true` matter: without them the internal handlers and
  validators are skipped.
- The host calls `Add<Module>Module()` and registers `NpgsqlDataSource` and `TimeProvider` once.
- Decorators are shared, so the host applies them once, after all modules are registered. With
  Scrutor the last one applied is the outermost, so the order is validation, errors, logging. Apply
  them to both command and query handlers. `AddCommandHandlerDecorators()` in
  `JobHuntTracker.Common` does this for commands.
- FastEndpoints throws at startup while no endpoint exists, which also breaks `dotnet ef`. In the first
  module, add `AddFastEndpoints()` and `UseFastEndpoints()` together with the first slice, and check
  that it discovers endpoints in the module's assembly.

## 5. Finish

Add use cases with the `add-vertical-slice` skill, one at a time. Then follow the
`verify-architecture` skill.

Do not add an outbox, messaging, permissions or empty placeholder types in advance.
