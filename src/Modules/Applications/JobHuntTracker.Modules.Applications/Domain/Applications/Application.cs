using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Domain.Applications;

public sealed class Application
{
    public const int CompanyMaxLength = 200;
    public const int PositionMaxLength = 200;
    public const int JobDescriptionMaxLength = 20_000;

    // Used by EF Core only.
    private Application()
    {
    }

    public Guid Id { get; private set; }

    public string Company { get; private set; } = string.Empty;

    public string Position { get; private set; } = string.Empty;

    /// <summary>The text of the job ad, kept because ads are often taken down.</summary>
    public string JobDescription { get; private set; } = string.Empty;

    /// <summary>The work is done under a B2B contract, not as an employee.</summary>
    public bool IsB2B { get; private set; }

    /// <summary>The job is in Serbia.</summary>
    public bool IsInSerbia { get; private set; }

    public ApplicationStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public static Result<Application> Create(
        string company,
        string position,
        string jobDescription,
        bool isB2B,
        bool isInSerbia,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(company))
        {
            return Result.Failure<Application>(ApplicationErrors.CompanyRequired);
        }

        string trimmedCompany = company.Trim();
        if (trimmedCompany.Length > CompanyMaxLength)
        {
            return Result.Failure<Application>(ApplicationErrors.CompanyTooLong);
        }

        if (string.IsNullOrWhiteSpace(position))
        {
            return Result.Failure<Application>(ApplicationErrors.PositionRequired);
        }

        string trimmedPosition = position.Trim();
        if (trimmedPosition.Length > PositionMaxLength)
        {
            return Result.Failure<Application>(ApplicationErrors.PositionTooLong);
        }

        if (string.IsNullOrWhiteSpace(jobDescription))
        {
            return Result.Failure<Application>(ApplicationErrors.JobDescriptionRequired);
        }

        string trimmedJobDescription = jobDescription.Trim();
        if (trimmedJobDescription.Length > JobDescriptionMaxLength)
        {
            return Result.Failure<Application>(ApplicationErrors.JobDescriptionTooLong);
        }

        Application application = new()
        {
            Id = Guid.CreateVersion7(),
            Company = trimmedCompany,
            Position = trimmedPosition,
            JobDescription = trimmedJobDescription,
            IsB2B = isB2B,
            IsInSerbia = isInSerbia,
            Status = ApplicationStatus.Applied,
            CreatedAtUtc = createdAtUtc,
        };

        return Result.Success(application);
    }
}
