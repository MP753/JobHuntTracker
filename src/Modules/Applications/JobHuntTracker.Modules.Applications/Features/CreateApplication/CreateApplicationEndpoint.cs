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

        // By default FastEndpoints lets a query string value override the same field in the body.
        RequestBinder(new RequestBinder<CreateApplicationCommand>(BindingSource.JsonBody));

        // The project has no authentication yet. Decide access before the API is reachable by others.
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
