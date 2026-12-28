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
            command.JobDescription,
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
