using Microsoft.Extensions.Logging;

namespace JobHuntTracker.Common.Tests.Decorators;

internal sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);
