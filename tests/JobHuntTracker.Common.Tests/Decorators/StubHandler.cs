namespace JobHuntTracker.Common.Tests.Decorators;

internal sealed class StubHandler(Func<Result<int>> handle) : ICommandHandler<TestCommand, int>
{
    public int CallCount { get; private set; }

    public CancellationToken ReceivedToken { get; private set; }

    public Task<Result<int>> Handle(TestCommand command, CancellationToken cancellationToken)
    {
        CallCount++;
        ReceivedToken = cancellationToken;

        return Task.FromResult(handle());
    }
}
