using JobHuntTracker.Common;

namespace JobHuntTracker.Modules.Applications.Domain.Applications;

public static class ApplicationErrors
{
    public static readonly Error CompanyRequired =
        new("Applications.CompanyRequired", "Company is required.", ErrorType.Validation);

    public static readonly Error CompanyTooLong = new(
        "Applications.CompanyTooLong",
        $"Company must not exceed {Application.CompanyMaxLength} characters.",
        ErrorType.Validation);

    public static readonly Error PositionRequired =
        new("Applications.PositionRequired", "Position is required.", ErrorType.Validation);

    public static readonly Error PositionTooLong = new(
        "Applications.PositionTooLong",
        $"Position must not exceed {Application.PositionMaxLength} characters.",
        ErrorType.Validation);

    public static readonly Error JobDescriptionRequired =
        new("Applications.JobDescriptionRequired", "Job description is required.", ErrorType.Validation);

    public static readonly Error JobDescriptionTooLong = new(
        "Applications.JobDescriptionTooLong",
        $"Job description must not exceed {Application.JobDescriptionMaxLength} characters.",
        ErrorType.Validation);

    public static readonly Error ExpectedSalaryTooLong = new(
        "Applications.ExpectedSalaryTooLong",
        $"Expected salary must not exceed {Application.ExpectedSalaryMaxLength} characters.",
        ErrorType.Validation);

    public static readonly Error SalaryRangeTooLong = new(
        "Applications.SalaryRangeTooLong",
        $"Salary range must not exceed {Application.SalaryRangeMaxLength} characters.",
        ErrorType.Validation);

    public static readonly Error ConclusionTooLong = new(
        "Applications.ConclusionTooLong",
        $"Conclusion must not exceed {Application.ConclusionMaxLength} characters.",
        ErrorType.Validation);
}
