# Slice templates

Example module: `Applications`, with the PostgreSQL schema `applications`. Replace the names, and
adjust to the shared types in the code if they differ. The templates assume:

- `ICommandHandler<TCommand, TResponse>` and `IQueryHandler<TQuery, TResponse>` with
  `Task<Result<TResponse>> Handle(..., CancellationToken)`
- `Error(Code, Message, ErrorType)` and `Result.Success(value)` / `Result.Failure<T>(error)`
- `error.ToProblem()` in `JobHuntTracker.Common.Web`, which maps an `Error` to an HTTP problem response
- all other shared types in the namespace `JobHuntTracker.Common`

## Domain

### `Domain/Applications/Application.cs`

```csharp
using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Domain.Applications;

public sealed class Application
{
    // Used by EF Core only.
    private Application()
    {
    }

    public Guid Id { get; private set; }

    public string Company { get; private set; } = string.Empty;

    public string Position { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }

    public static Result<Application> Create(string company, string position, DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(company))
        {
            return Result.Failure<Application>(ApplicationErrors.CompanyRequired);
        }

        if (string.IsNullOrWhiteSpace(position))
        {
            return Result.Failure<Application>(ApplicationErrors.PositionRequired);
        }

        Application application = new()
        {
            Id = Guid.CreateVersion7(),
            Company = company.Trim(),
            Position = position.Trim(),
            CreatedAtUtc = createdAtUtc,
        };

        return Result.Success(application);
    }
}
```

### `Domain/Applications/ApplicationErrors.cs`

```csharp
using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Domain.Applications;

public static class ApplicationErrors
{
    public static readonly Error CompanyRequired =
        new("Applications.CompanyRequired", "Company is required.", ErrorType.Validation);

    public static readonly Error PositionRequired =
        new("Applications.PositionRequired", "Position is required.", ErrorType.Validation);

    public static readonly Error NotFound =
        new("Applications.NotFound", "Application was not found.", ErrorType.NotFound);
}
```

## Command slice

### `Features/CreateApplication/CreateApplicationCommand.cs`

```csharp
using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

public sealed record CreateApplicationCommand(string Company, string Position) : ICommand<Guid>;
```

### `Features/CreateApplication/CreateApplicationCommandHandler.cs`

```csharp
using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Data;
using JobHuntTracker.Modules.Applications.Domain.Applications;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

internal sealed class CreateApplicationCommandHandler(ApplicationsDbContext dbContext, TimeProvider timeProvider)
    : ICommandHandler<CreateApplicationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateApplicationCommand command, CancellationToken cancellationToken)
    {
        Result<Application> result = Application.Create(
            command.Company,
            command.Position,
            timeProvider.GetUtcNow().UtcDateTime);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        dbContext.Applications.Add(result.Value);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(result.Value.Id);
    }
}
```

### `Features/CreateApplication/CreateApplicationCommandValidator.cs`

```csharp
using FluentValidation;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

internal sealed class CreateApplicationCommandValidator : AbstractValidator<CreateApplicationCommand>
{
    public CreateApplicationCommandValidator()
    {
        RuleFor(command => command.Company).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Position).NotEmpty().MaximumLength(200);
    }
}
```

### `Features/CreateApplication/CreateApplicationEndpoint.cs`

```csharp
using FastEndpoints;
using JobHuntTracker.Common;
using JobHuntTracker.Common.Web;
using Microsoft.AspNetCore.Http;
using ICreateApplicationHandler = JobHuntTracker.Common.ICommandHandler<
    JobHuntTracker.Modules.Applications.Features.CreateApplication.CreateApplicationCommand,
    System.Guid>;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

internal sealed class CreateApplicationEndpoint(ICreateApplicationHandler handler)
    : Endpoint<CreateApplicationCommand, Guid>
{
    public override void Configure()
    {
        Post("/api/applications");
        RequestBinder(new RequestBinder<CreateApplicationCommand>(BindingSource.JsonBody));
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateApplicationCommand req, CancellationToken ct)
    {
        Result<Guid> result = await handler.Handle(req, ct);

        await Send.ResultAsync(result.IsFailure
            ? result.Error.ToProblem()
            : Results.Created($"/api/applications/{result.Value}", result.Value));
    }
}
```

`AllowAnonymous()` is here only because the project has no authentication yet. Decide access for
each endpoint.

A command that changes an existing aggregate loads it first, returns `NotFound` when it is missing,
calls one behavior method, and saves only if that succeeded.

## Query slice

### `Features/GetApplication/GetApplicationQuery.cs`

```csharp
using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Features.GetApplication;

public sealed record GetApplicationQuery(Guid Id) : IQuery<GetApplicationResponse>;
```

### `Features/GetApplication/GetApplicationResponse.cs`

```csharp
namespace JobHuntTracker.Modules.Applications.Features.GetApplication;

public sealed record GetApplicationResponse(Guid Id, string Company, string Position, DateTime CreatedAtUtc);
```

### `Features/GetApplication/GetApplicationQueryHandler.cs`

```csharp
using Dapper;
using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Domain.Applications;
using Npgsql;

namespace JobHuntTracker.Modules.Applications.Features.GetApplication;

internal sealed class GetApplicationQueryHandler(NpgsqlDataSource dataSource)
    : IQueryHandler<GetApplicationQuery, GetApplicationResponse>
{
    private const string Sql =
        """
        SELECT
            a.id AS Id,
            a.company AS Company,
            a.position AS Position,
            a.created_at_utc AS CreatedAtUtc
        FROM applications.applications a
        WHERE a.id = @Id
        """;

    public async Task<Result<GetApplicationResponse>> Handle(
        GetApplicationQuery query,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = await dataSource.OpenConnectionAsync(cancellationToken);

        CommandDefinition command = new(Sql, new { query.Id }, cancellationToken: cancellationToken);
        GetApplicationResponse? response =
            await connection.QuerySingleOrDefaultAsync<GetApplicationResponse>(command);

        return response is null
            ? Result.Failure<GetApplicationResponse>(ApplicationErrors.NotFound)
            : Result.Success(response);
    }
}
```

### `Features/GetApplication/GetApplicationEndpoint.cs`

```csharp
using FastEndpoints;
using JobHuntTracker.Common;
using JobHuntTracker.Common.Web;
using Microsoft.AspNetCore.Http;

namespace JobHuntTracker.Modules.Applications.Features.GetApplication;

internal sealed class GetApplicationEndpoint(IQueryHandler<GetApplicationQuery, GetApplicationResponse> handler)
    : Endpoint<GetApplicationQuery, GetApplicationResponse>
{
    public override void Configure()
    {
        Get("/api/applications/{Id}");
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetApplicationQuery req, CancellationToken ct)
    {
        Result<GetApplicationResponse> result = await handler.Handle(req, ct);

        await Send.ResultAsync(result.IsFailure ? result.Error.ToProblem() : Results.Ok(result.Value));
    }
}
```
