using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

// The flags are nullable so that the validator can tell a missing value from false.
public sealed record CreateApplicationCommand(
    string Company,
    string Position,
    string JobDescription,
    bool? IsB2B,
    bool? IsInSerbia) : ICommand<Guid>
{
    public string? ExpectedSalary { get; init; }

    public string? SalaryRange { get; init; }

    public string? Conclusion { get; init; }
}
