using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

public sealed record CreateApplicationCommand(string Company, string Position, string JobDescription)
    : ICommand<Guid>;
