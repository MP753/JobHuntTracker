using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace JobHuntTracker.Common.Decorators;

/// <summary>
/// Logs only the use case name, duration and outcome. The command and error messages may hold
/// personal data, so they are never logged here.
/// </summary>
public sealed class LoggingCommandHandlerDecorator<TCommand, TResponse>(
    ICommandHandler<TCommand, TResponse> innerHandler,
    ILogger<LoggingCommandHandlerDecorator<TCommand, TResponse>> logger)
    : ICommandHandler<TCommand, TResponse>
    where TCommand : ICommand<TResponse>
{
    private static readonly string UseCase = typeof(TCommand).Name;

    public async Task<Result<TResponse>> Handle(TCommand command, CancellationToken cancellationToken)
    {
        long startedAt = Stopwatch.GetTimestamp();

        try
        {
            Result<TResponse> result = await innerHandler.Handle(command, cancellationToken);
            double elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;

            if (result.IsSuccess)
            {
                logger.UseCaseSucceeded(UseCase, elapsedMs);
            }
            else
            {
                logger.UseCaseFailed(UseCase, result.Error.Code, elapsedMs);
            }

            return result;
        }
        catch (OperationCanceledException)
        {
            double elapsedMs = Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds;
            logger.UseCaseCanceled(UseCase, elapsedMs);

            throw;
        }
    }
}
