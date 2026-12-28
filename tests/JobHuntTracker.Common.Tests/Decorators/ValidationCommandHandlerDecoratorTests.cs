using FluentValidation;
using JobHuntTracker.Common.Decorators;
using Xunit;

namespace JobHuntTracker.Common.Tests.Decorators;

public sealed class ValidationCommandHandlerDecoratorTests
{
    private readonly StubHandler _handler = new(() => Result.Success(1));

    [Fact]
    public async Task ValidCommand_CallsHandler()
    {
        Result<int> result = await Handle(new TestCommand("valid"), RequiredName(), MaxLengthName());

        Assert.Equal(1, result.Value);
        Assert.Equal(1, _handler.CallCount);
        Assert.Equal(TestContext.Current.CancellationToken, _handler.ReceivedToken);
    }

    [Fact]
    public async Task NoValidators_CallsHandler()
    {
        Result<int> result = await Handle(new TestCommand(string.Empty));

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _handler.CallCount);
    }

    [Fact]
    public async Task InvalidCommand_ReturnsFailuresPerFieldWithoutCallingHandler()
    {
        Result<int> result = await Handle(new TestCommand(string.Empty), RequiredName());

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(["name required"], result.Error.ValidationFailures![nameof(TestCommand.Name)]);
        Assert.Equal(0, _handler.CallCount);
    }

    [Fact]
    public async Task SeveralInvalidFields_KeepsFailuresPerField()
    {
        InlineValidator<TestCommand> requiredEmail = [];
        requiredEmail.RuleFor(command => command.Email).NotEmpty().WithMessage("email required");

        Result<int> result = await Handle(new TestCommand(string.Empty), RequiredName(), requiredEmail);

        IReadOnlyDictionary<string, string[]> failures = result.Error.ValidationFailures!;
        Assert.Equal(2, failures.Count);
        Assert.Equal(["name required"], failures[nameof(TestCommand.Name)]);
        Assert.Equal(["email required"], failures[nameof(TestCommand.Email)]);
    }

    [Fact]
    public async Task SeveralFailingValidators_CollectsAllFailures()
    {
        InlineValidator<TestCommand> alwaysFails = [];
        alwaysFails.RuleFor(command => command.Name).Must(_ => false).WithMessage("always fails");

        Result<int> result = await Handle(new TestCommand("too long"), MaxLengthName(), alwaysFails);

        Assert.Equal(
            ["name too long", "always fails"],
            result.Error.ValidationFailures![nameof(TestCommand.Name)]);
    }

    [Fact]
    public async Task CanceledToken_StopsValidation()
    {
        ValidationCommandHandlerDecorator<TestCommand, int> decorator = new(_handler, [RequiredName()]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => decorator.Handle(new TestCommand("valid"), new CancellationToken(canceled: true)));

        Assert.Equal(0, _handler.CallCount);
    }

    private static InlineValidator<TestCommand> RequiredName()
    {
        InlineValidator<TestCommand> validator = [];
        validator.RuleFor(command => command.Name).NotEmpty().WithMessage("name required");

        return validator;
    }

    private static InlineValidator<TestCommand> MaxLengthName()
    {
        InlineValidator<TestCommand> validator = [];
        validator.RuleFor(command => command.Name).MaximumLength(5).WithMessage("name too long");

        return validator;
    }

    private Task<Result<int>> Handle(TestCommand command, params IValidator<TestCommand>[] validators) =>
        new ValidationCommandHandlerDecorator<TestCommand, int>(_handler, validators)
            .Handle(command, TestContext.Current.CancellationToken);
}
