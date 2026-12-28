# JobHunt Tracker

Portfolio project for tracking job applications. It demonstrates DDD, CQRS and vertical slices
in a .NET 10 modular monolith, built with AI agents under human review.

**Current state:** work in progress

## Stack

- .NET 10, C#, nullable enabled
- FastEndpoints for HTTP endpoints
- Our own `ICommand` / `IQuery` handlers for CQRS (not MediatR, not the FastEndpoints command bus)
- EF Core for commands, Dapper for queries
- PostgreSQL, one schema per module
- FluentValidation
- Scrutor for handler registration and decoration

## Architecture

- Each module lives in `src/Modules/<Module>/` and owns its domain, features and data.
- Each module has two projects: the module itself and its `.Contracts`. Other modules may reference
  only `.Contracts`.
- Domain code does not depend on FastEndpoints, FluentValidation or persistence.
- Aggregates protect their own invariants: private setters, behavior methods, no public state changes.
- Commands change state and use EF Core: load the aggregate, call its behavior, save.
- Queries only read and use Dapper: SQL projected straight into a response DTO, no aggregates.
- Expected failures return `Result` / `Result<T>`. Exceptions are for unexpected faults.

## Cross-cutting concerns

Use the decorator pattern around handlers, registered with Scrutor. Handlers contain only use case
logic. From the outside in:

1. **Logging**: use case name, duration and outcome. Never log personal data.
2. **Errors**: logs an unexpected exception and turns it into a failed `Result`. Lets cancellation
   through. Exception messages never contain user data, and EF Core's
   `EnableSensitiveDataLogging` stays off.
3. **Validation**: runs the FluentValidation validators and returns a failed `Result` before the
   handler is called.

## Vertical slices

One folder per use case, one type per file:

    CreateApplication/
      CreateApplicationCommand.cs
      CreateApplicationCommandHandler.cs
      CreateApplicationCommandValidator.cs
      CreateApplicationEndpoint.cs

Endpoints stay thin: call the handler and map the result to HTTP. Share code between slices only
when the duplication is real, not in advance.

## Code style

- `.editorconfig` is authoritative. Use explicit types; `var` only when the type is apparent.
- File-scoped namespaces, braces always, `sealed` by default.
- Warnings are errors. Fix the cause; do not suppress a rule or edit `.editorconfig` to get a
  build through without asking.
- Package versions go in `Directory.Packages.props`, never in a `.csproj`.
- Shared build settings go in `Directory.Build.props`; do not repeat them in projects.

## Working agreement

- Propose a short plan before adding a module, a package or a cross-module dependency.
- Do only what was asked. Suggest extras instead of adding them.
- Work in small steps, one slice at a time, with tests for its behavior.
- Never weaken or delete a test to make a change pass.
- Report what was verified and what was not.
- Commit or push only when asked.

## Commits

- Conventional Commits: `type(scope): summary`, e.g. `feat(applications): add CreateApplication slice`.
- Types: feat, fix, refactor, test, docs, build, chore. Scope is the module name, if any.
- Summary in English, imperative, max 72 characters. The body explains why, not what.
- One slice or one logical change per commit.

## Commands

    dotnet build JobHuntTracker.slnx
    dotnet test JobHuntTracker.slnx
