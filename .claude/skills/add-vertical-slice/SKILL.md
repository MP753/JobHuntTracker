---
name: add-vertical-slice
description: >-
  Adds or changes one use case inside an existing module as a vertical slice: aggregate behavior,
  command (EF Core) or query (Dapper), handler, validator, FastEndpoints endpoint and tests. Use when
  adding or modifying a feature, command, query or HTTP endpoint.
---

# Add a vertical slice

`CLAUDE.md` holds the rules. This skill gives the order of work and the easy mistakes. Read
[slice-templates.md](references/slice-templates.md) before writing code.

## Before you start

Check that these exist in the code:

- the module, under `src/Modules/<Module>/`. If not, use the `scaffold-module` skill.
- the shared types: `Result`, `Error`, `ICommand`, `IQuery` and their handler interfaces
- the logging, error and validation decorators
- a test project for the module

If something is missing, stop and propose a short plan for it. Do not create it as a side effect of
a slice. If the real types differ from the templates, follow the real types.

Work on one use case at a time.

## Steps

1. **Domain**, only when a rule or state change is needed. Put the behavior on the aggregate, in a
   method that returns `Result`. Keep setters private and errors in `<Aggregate>Errors`.
2. **Slice folder**: `Features/<UseCase>/`, one type per file.
   - Command: `<UseCase>Command`, `<UseCase>CommandHandler`, `<UseCase>CommandValidator`,
     `<UseCase>Endpoint`
   - Query: `<UseCase>Query`, `<UseCase>QueryHandler`, `<UseCase>Response`, `<UseCase>Endpoint`, and
     a validator only if the input needs one
3. **Handler**
   - Command: load the aggregate with EF Core, call its behavior, return early on failure, save once.
     Get the time from `TimeProvider`.
   - Query: Dapper SQL projected into the response record. Prefix every table with the module's
     schema, pass values as parameters, and pass the `CancellationToken` through `CommandDefinition`.
4. **Validator** checks the shape of the input: required, length, format. Business rules stay in the
   aggregate, even when that repeats a simple check.
5. **Endpoint**: call the handler and map the result to HTTP. Endpoints require authentication by
   default; if the use case should be public, ask before using `AllowAnonymous()`.
6. **Persistence**: if the model changed, update the entity configuration and add a migration.
   Review the generated migration before keeping it.
7. **Tests**: aggregate rules as unit tests, plus the slice's success case and each expected failure.

Handlers and validators are found by assembly scanning, so a slice needs no registration of its own.

## Easy mistakes

- **Validating, logging or catching exceptions in a handler.** The decorators do this.
- **Using FastEndpoints' `Validator<T>`.** It runs in the HTTP pipeline, outside our decorators.
  Use FluentValidation's `AbstractValidator<T>`.
- **Using FastEndpoints' `ICommand` or `ICommandHandler`.** The names match ours. In an endpoint that
  imports both namespaces the compiler reports an ambiguous reference; use an alias, as in the
  template. In other files do not import `FastEndpoints` at all.
- **Letting the query string override the body.** FastEndpoints binds both by default. Limit commands to
  the sources they need, as the template does with `BindingSource.JsonBody`. Add
  `BindingSource.RouteValues` when an id comes from the route.
- **Validating text the aggregate changes.** If the aggregate trims a value, measure the trimmed length
  in the validator too.
- **Reading another module's tables or internal types.** Use its `Contracts`.
- **Loading an aggregate in a query**, or returning one from an endpoint.

## Finish

Follow the `verify-architecture` skill.
