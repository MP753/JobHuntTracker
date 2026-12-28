namespace JobHuntTracker.Common;

public sealed record Error(string Code, string Message, ErrorType Type)
{
    /// <summary>Messages per input field. Set only for errors that come from validators.</summary>
    public IReadOnlyDictionary<string, string[]>? ValidationFailures { get; init; }
}
