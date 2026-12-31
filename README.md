# JobHunt Tracker

A .NET 10 modular monolith for tracking job applications, built with Claude Code as an AI pair
programmer. Work in progress.

## What works today

- `POST /api/applications` saves an application together with the text of the job ad, because ads
  are often taken down.

## How it is built

I plan and review the work, and Claude Code writes most of the code. Each step follows the same path:

1. I approve a short plan.
2. The agent follows the architecture rules in [CLAUDE.md](CLAUDE.md) and the skills in
   [.claude/skills](.claude/skills).
3. A hook builds the solution before the agent can finish. Warnings count as errors.
4. An AI code review looks for problems, and I decide what gets fixed.
5. When a mistake could happen again, the skill is updated.

The [merged pull requests](https://github.com/MP753/JobHuntTracker/pulls?q=is%3Apr+is%3Amerged)
describe the decisions, what the reviews found and what was not covered yet.

## Architecture

- Each module owns its domain, features and database schema. Other modules can use only its contracts.
- Each use case is one folder: command, handler, validator and endpoint.
- Validation, error handling and logging are decorators, so handlers contain only use case logic.
- Commands use EF Core. Queries will use Dapper.

## Run locally

You need the .NET 10 SDK and Docker.

1. Copy `.env.example` to `.env` and set a password.
2. Store the connection string outside the repository, with the same password:

       dotnet user-secrets set "ConnectionStrings:Database" "Host=127.0.0.1;Port=5432;Database=jobhunt;Username=jobhunt;Password=<password>" --project src/JobHuntTracker.Api

3. Start PostgreSQL and apply the migrations:

       docker compose up -d --wait
       dotnet tool restore
       dotnet ef database update --project src/Modules/Applications/JobHuntTracker.Modules.Applications --startup-project src/JobHuntTracker.Api

4. Start the API on http://localhost:5080:

       dotnet run --project src/JobHuntTracker.Api

## Run the tests

Docker must be running: the API tests start their own temporary PostgreSQL container.

    dotnet test JobHuntTracker.slnx

## Open pull requests from Claude Code (optional)

[.mcp.json](.mcp.json) connects Claude Code to GitHub's MCP server, limited to one tool:
`create_pull_request`. The application does not need it.

1. Create a fine-grained GitHub token for this repository only, with **Pull requests: Read and write**
   and **Contents: Read-only**. Let it expire in 90 days or less.
2. Store it in a user environment variable named `GITHUB_PAT`, never in a file in the repository.
3. Restart the editor and approve the `github` server when Claude Code asks.

The one-tool limit applies only to the MCP server. Any program you run can read the token, so its
permissions and expiry are the real protection.
