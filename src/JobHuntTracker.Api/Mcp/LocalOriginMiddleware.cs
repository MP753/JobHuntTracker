using Microsoft.Extensions.Primitives;

namespace JobHuntTracker.Api.Mcp;

/// <summary>
/// Rejects requests sent by web pages that are not local, as the MCP specification requires. Clients such as
/// Claude Code send no Origin header.
/// </summary>
internal static class LocalOriginMiddleware
{
    public static Task Invoke(HttpContext context, RequestDelegate next)
    {
        StringValues origins = context.Request.Headers.Origin;
        if (origins.All(IsLocal))
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        return Task.CompletedTask;
    }

    private static bool IsLocal(string? origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && uri.IsLoopback;
}
