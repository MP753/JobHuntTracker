using JobHuntTracker.Common;
using JobHuntTracker.Modules.Applications.Data;
using JobHuntTracker.Modules.Applications.Domain.Applications;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

internal sealed class CreateApplicationCommandHandler(ApplicationsDbContext dbContext, TimeProvider timeProvider)
    : ICommandHandler<CreateApplicationCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CreateApplicationCommand command, CancellationToken cancellationToken)
    {
        // The validator has already rejected missing flags.
        Result<Application> result = Application.Create(
            command.Company,
            command.Position,
            command.JobDescription,
            command.IsB2B!.Value,
            command.IsInSerbia!.Value,
            timeProvider.GetUtcNow().UtcDateTime);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        Application application = result.Value;
        Result details = application.SetDetails(command.ExpectedSalary, command.SalaryRange, command.Conclusion);
        if (details.IsFailure)
        {
            return Result.Failure<Guid>(details.Error);
        }

        dbContext.Applications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success(application.Id);
    }
}
