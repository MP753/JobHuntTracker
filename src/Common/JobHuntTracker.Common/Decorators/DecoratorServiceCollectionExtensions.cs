using Microsoft.Extensions.DependencyInjection;

namespace JobHuntTracker.Common.Decorators;

public static class DecoratorServiceCollectionExtensions
{
    /// <summary>
    /// Wraps every registered command handler. Call it once, after all modules are registered:
    /// handlers added later are not decorated.
    /// </summary>
    public static IServiceCollection AddCommandHandlerDecorators(this IServiceCollection services)
    {
        // The last one applied is the outermost: Logging > Errors > Validation > handler.
        // TryDecorate, because Decorate throws while no module has a command handler.
        services.TryDecorate(typeof(ICommandHandler<,>), typeof(ValidationCommandHandlerDecorator<,>));
        services.TryDecorate(typeof(ICommandHandler<,>), typeof(ErrorCommandHandlerDecorator<,>));
        services.TryDecorate(typeof(ICommandHandler<,>), typeof(LoggingCommandHandlerDecorator<,>));

        return services;
    }
}
