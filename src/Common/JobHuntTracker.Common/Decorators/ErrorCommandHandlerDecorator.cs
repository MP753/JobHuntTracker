using Microsoft.Extensions.Logging;

namespace JobHuntTracker.Common.Decorators;

public sealed class ErrorCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> innerHandler,
    ILogger<ErrorCommandHandlerDecorator<TCommand, TResponse>> logger)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        try
        {
            return await innerHandler.Handle(command, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.UseCaseThrew(exception, typeof(TCommand).Name);

            return Result.Failure<TResponse>(
                new Error("Unexpected", "An unexpected error occurred.", ErrorType.Failure));
        }
    }
}
