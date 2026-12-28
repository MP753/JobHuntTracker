namespace JobHuntTracker.Common;

public sealed class Result<TValue> : Result
{
    internal Result(TValue? value, Error? error)
        : base(error)
    {
        Value = value;
    }

    public TValue Value => IsSuccess
        ? field
        : throw new InvalidOperationException("A failed result has no value.");
}
