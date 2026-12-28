using Microsoft.Extensions.Logging;

namespace JobHuntTracker.Common.Decorators;

internal static partial class UseCaseLog
{
    [LoggerMessage(LogLevel.Information, "{UseCase} succeeded in {ElapsedMs} ms")]
    public static partial void UseCaseSucceeded(this ILogger logger, string useCase, double elapsedMs);

    [LoggerMessage(LogLevel.Warning, "{UseCase} failed with {ErrorCode} in {ElapsedMs} ms")]
    public static partial void UseCaseFailed(
        this ILogger logger,
        string useCase,
        string errorCode,
        double elapsedMs);

    [LoggerMessage(LogLevel.Information, "{UseCase} was canceled after {ElapsedMs} ms")]
    public static partial void UseCaseCanceled(this ILogger logger, string useCase, double elapsedMs);

    [LoggerMessage(LogLevel.Error, "{UseCase} threw an unexpected exception")]
    public static partial void UseCaseThrew(this ILogger logger, Exception exception, string useCase);
}
