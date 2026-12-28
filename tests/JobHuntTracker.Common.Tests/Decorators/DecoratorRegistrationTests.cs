using FluentValidation;
using JobHuntTracker.Common.Decorators;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace JobHuntTracker.Common.Tests.Decorators;

public sealed class DecoratorRegistrationTests
{
    private readonly RecordingLogger<LoggingCommandHandlerDecorator<TestCommand, int>> _outcomeLog = new();
    private readonly RecordingLogger<ErrorCommandHandlerDecorator<TestCommand, int>> _exceptionLog = new();

    [Fact]
    public async Task InvalidCommand_IsRejectedAndOutcomeIsLogged()
    {
        StubHandler handler = new(() => Result.Success(1));
        InlineValidator<TestCommand> validator = [];
        validator.RuleFor(command => command.Name).NotEmpty();

        Result<int> result = await Handle(handler, validator);

        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0, handler.CallCount);
        Assert.Contains("Validation.Failed", Assert.Single(_outcomeLog.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThrowingHandler_BecomesFailureBeforeOutcomeIsLogged()
    {
        StubHandler handler = new(() => throw new InvalidOperationException("broken"));

        Result<int> result = await Handle(handler, []);

        Assert.Equal("Unexpected", result.Error.Code);
        Assert.Single(_exceptionLog.Entries);
        Assert.Contains("Unexpected", Assert.Single(_outcomeLog.Entries).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ThrowingValidator_BecomesFailure()
    {
        InlineValidator<TestCommand> validator = [];
        validator.RuleFor(command => command.Name).Must(_ => throw new InvalidOperationException("broken"));

        Result<int> result = await Handle(new StubHandler(() => Result.Success(1)), validator);

        Assert.Equal("Unexpected", result.Error.Code);
    }

    [Fact]
    public void NoHandlers_DoesNotThrow()
    {
        Assert.Empty(new ServiceCollection().AddCommandHandlerDecorators());
    }

    private async Task<Result<int>> Handle(StubHandler handler, InlineValidator<TestCommand> validator)
    {
        await using ServiceProvider provider = new ServiceCollection()
            .AddSingleton<ILogger<LoggingCommandHandlerDecorator<TestCommand, int>>>(_outcomeLog)
            .AddSingleton<ILogger<ErrorCommandHandlerDecorator<TestCommand, int>>>(_exceptionLog)
            .AddSingleton<IValidator<TestCommand>>(validator)
            .AddScoped<ICommandHandler<TestCommand, int>>(_ => handler)
            .AddCommandHandlerDecorators()
            .BuildServiceProvider();

        await using AsyncServiceScope scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider
            .GetRequiredService<ICommandHandler<TestCommand, int>>()
            .Handle(new TestCommand(string.Empty), TestContext.Current.CancellationToken);
    }
}
