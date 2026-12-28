using FluentValidation;
using FluentValidation.Results;

namespace JobHuntTracker.Common.Decorators;

public sealed class ValidationCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> innerHandler,
    IEnumerable<IValidator<TCommand>> validators)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        List<ValidationFailure> failures = [];

        // One at a time: validators may share a scoped DbContext, which is not thread-safe.
        foreach (IValidator<TCommand> validator in validators)
        {
            ValidationResult validationResult = await validator.ValidateAsync(command, cancellationToken);
            failures.AddRange(validationResult.Errors);
        }

        if (failures.Count == 0)
        {
            return await innerHandler.Handle(command, cancellationToken);
        }

        Error error = new("Validation.Failed", "One or more validation errors occurred.", ErrorType.Validation)
        {
            ValidationFailures = failures
                .GroupBy(failure => failure.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(failure => failure.ErrorMessage).ToArray()),
        };

        return Result.Failure<TResponse>(error);
    }
}
