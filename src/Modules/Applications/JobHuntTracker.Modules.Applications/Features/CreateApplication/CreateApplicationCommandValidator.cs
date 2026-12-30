using FluentValidation;
using JobHuntTracker.Modules.Applications.Domain.Applications;

namespace JobHuntTracker.Modules.Applications.Features.CreateApplication;

internal sealed class CreateApplicationCommandValidator : AbstractValidator<CreateApplicationCommand>
{
    public CreateApplicationCommandValidator()
    {
        ValidateText(RuleFor(command => command.Company), Application.CompanyMaxLength);
        ValidateText(RuleFor(command => command.Position), Application.PositionMaxLength);
        ValidateText(RuleFor(command => command.JobDescription), Application.JobDescriptionMaxLength);
        RuleFor(command => command.IsB2B).NotNull();
        RuleFor(command => command.IsInSerbia).NotNull();
    }

    private static void ValidateText(IRuleBuilder<CreateApplicationCommand, string> rule, int maxLength)
    {
        rule
            .NotEmpty()
            // The aggregate trims the text, so surrounding whitespace does not count here either.
            .Must(text => text is null || text.Trim().Length <= maxLength)
            .WithMessage($"'{{PropertyName}}' must not exceed {maxLength} characters.")
            // PostgreSQL cannot store this character in a text column.
            .Must(text => text is null || !text.Contains('\0', StringComparison.Ordinal))
            .WithMessage("'{PropertyName}' must not contain null characters.");
    }
}
