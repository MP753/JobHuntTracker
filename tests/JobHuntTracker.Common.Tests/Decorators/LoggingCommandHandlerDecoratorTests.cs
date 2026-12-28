using JobHuntTracker.Common.Decorators;
using Microsoft.Extensions.Logging;
using Xunit;

namespace JobHuntTracker.Common.Tests.Decorators;

public sealed class LoggingCommandHandlerDecoratorTests
{
    private static readonly TestCommand Command = new("Jane Doe");

    private readonly RecordingLogger<LoggingCommandHandlerDecorator<TestCommand, int>> _logger = new();

    [Fact]
    public async Task Success_LogsUseCaseWithoutCommandData()
    {
        StubHandler handler = new(() => Result.Success(1));
        LoggingCommandHandlerDecorator<TestCommand, int> decorator = new(handler, _logger);

        Result<int> result = await decorator.Handle(Command, TestContext.Current.CancellationToken);

        Assert.Equal(1, result.Value);
        Assert.Equal(TestContext.Current.CancellationToken, handler.ReceivedToken);

        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.StartsWith("TestCommand succeeded in", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Command.Name, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Failure_LogsErrorCodeWithoutErrorMessage()
    {
        Error error = new("Test.Conflict", "Jane Doe already exists.", ErrorType.Conflict);

        Result<int> result = await Create(() => Result.Failure<int>(error))
            .Handle(Command, TestContext.Current.CancellationToken);

        Assert.Equal(error, result.Error);

        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("Test.Conflict", entry.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Jane Doe", entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cancellation_IsLoggedAndPassesThrough()
    {
        CancellationToken canceled = new(canceled: true);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Create(() => throw new OperationCanceledException(canceled)).Handle(Command, canceled));

        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, entry.Level);
        Assert.StartsWith("TestCommand was canceled after", entry.Message, StringComparison.Ordinal);
    }

    private LoggingCommandHandlerDecorator<TestCommand, int> Create(Func<Result<int>> handle) =>
        new(new StubHandler(handle), _logger);
}
