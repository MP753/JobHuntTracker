# JobHuntTracker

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
