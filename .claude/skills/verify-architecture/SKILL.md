---
name: verify-architecture
description: >-
  Checks a change before it is called done: warning-free build, tests, and a review of the diff
  against the module, domain and CQRS rules. Use before finishing any code change, or when a build or
  test failure points to an architecture rule.
---

# Verify a change

## 1. Build and test

    dotnet build JobHuntTracker.slnx
    dotnet test JobHuntTracker.slnx

The build must have no warnings. If the solution has no test projects, say so; a `dotnet test` run
with no tests is not a passing test run.

## 2. Review the diff

Read `git status` and `git diff`, including new files, and check what the build cannot:

- **Modules**: other modules are used only through `.Contracts`, in project references and in SQL.
- **Domain**: no FastEndpoints, FluentValidation, EF Core or Dapper. Private setters, and state
  changes only through behavior methods.
- **Commands** use EF Core and aggregates. **Queries** use Dapper, do not write, and return DTOs.
- **SQL**: every table has the module's schema prefix, and values are parameters.
- **Handlers**: no validation calls, logging or catch-all blocks.
- **Endpoints**: only call the handler and map the result. Access is a deliberate choice.
- **Logs**: no personal data, such as names, emails, notes or whole request objects.
- **Slices**: one folder per use case, one type per file.
- **Scope**: nothing beyond the request, and no unapproved package or cross-module dependency.

If architecture tests exist, they decide the rules they cover. If there are none yet and a module
exists, suggest adding them; do not add them unasked.

## 3. Fix the cause

| Symptom | Usual cause and fix |
| :--- | :--- |
| Analyzer or style error | Change the code. Do not suppress the rule or edit `.editorconfig` without asking. |
| `ICommandHandler` is an ambiguous reference | FastEndpoints has a type with the same name. Alias ours, as in the slice template. |
| A type from another module is inaccessible | It is internal to that module. Expose what is needed in its `.Contracts`; do not make it public or add `InternalsVisibleTo`. |
| No service registered for a handler | It is not picked up by the scan. Check the handler interface and `publicOnly: false`. |
| Validator never runs | It uses FastEndpoints' `Validator<T>`, the scan skips internal types, or the decorator is not applied. |
| `relation "..." does not exist` | The schema prefix is missing, or the migration was not applied. |
| A test fails after the change | Fix the code. If the test itself is wrong, explain why and ask before changing it. |

## 4. Report

State separately:

- **Verified**: the commands that ran and their results
- **Reviewed by reading only**
- **Not verified**, and why, for example no database was available
