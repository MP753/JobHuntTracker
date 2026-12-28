using JobHuntTracker.Common.Decorators;
using Microsoft.Extensions.Logging;
using Xunit;

namespace JobHuntTracker.Common.Tests.Decorators;

public sealed class ErrorCommandHandlerDecoratorTests
{
    private static readonly TestCommand Command = new("Jane Doe");

    private readonly RecordingLogger<ErrorCommandHandlerDecorator<TestCommand, int>> _logger = new();

    [Fact]
    public async Task NoException_ReturnsHandlerResult()
    {
        var expected = Result.Success(1);

        StubHandler handler = new(() => expected);
        ErrorCommandHandlerDecorator<TestCommand, int> decorator = new(handler, _logger);

        Result<int> result = await decorator.Handle(Command, TestContext.Current.CancellationToken);

        Assert.Same(expected, result);
        Assert.Equal(TestContext.Current.CancellationToken, handler.ReceivedToken);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task UnexpectedException_IsLoggedAndReturnedAsFailureWithoutDetails()
    {
        InvalidOperationException exception = new("secret detail");

        Result<int> result = await Create(() => throw exception)
            .Handle(Command, TestContext.Current.CancellationToken);

        Assert.Equal(
            new Error("Unexpected", "An unexpected error occurred.", ErrorType.Failure),
            result.Error);

        LogEntry entry = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
        Assert.DoesNotContain(Command.Name, entry.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestedCancellation_PassesThrough()
    {
        CancellationToken canceled = new(canceled: true);

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => Create(() => throw new OperationCanceledException(canceled)).Handle(Command, canceled));

        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task CancellationNobodyRequested_IsAFailure()
    {
        Result<int> result = await Create(() => throw new TaskCanceledException("timeout"))
            .Handle(Command, TestContext.Current.CancellationToken);

        Assert.Equal(ErrorType.Failure, result.Error.Type);
        Assert.Single(_logger.Entries);
    }

    private ErrorCommandHandlerDecorator<TestCommand, int> Create(Func<Result<int>> handle) =>
        new(new StubHandler(handle), _logger);
}
