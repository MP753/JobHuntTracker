namespace JobHuntTracker.Common;

// TResponse ties a command to its response type, so ICommandHandler<TCommand, TResponse> only
// compiles for the matching pair. S2326 cannot see that use.
#pragma warning disable S2326
public interface ICommand<TResponse>;
#pragma warning restore S2326
