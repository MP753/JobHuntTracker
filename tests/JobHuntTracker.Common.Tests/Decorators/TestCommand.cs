namespace JobHuntTracker.Common.Tests.Decorators;

public sealed record TestCommand(string Name, string Email = "") : ICommand<int>;
