using System.Text.Json;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace JobHuntTracker.Api.Mcp;

/// <summary>
/// Rejects tool calls with argument names that the tool does not have. Otherwise a misspelled optional
/// value is lost while the tool reports success.
/// </summary>
internal static class UnknownArgumentFilter
{
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Create(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, cancellationToken) =>
        {
            string[] unknown = FindUnknownArguments(context);

            return unknown.Length == 0
                ? await next(context, cancellationToken)
                : new CallToolResult
                {
                    Content = [new TextContentBlock { Text = $"Unknown arguments: {string.Join(", ", unknown)}." }],
                    IsError = true,
                };
        };

    private static string[] FindUnknownArguments(RequestContext<CallToolRequestParams> context)
    {
        if (context.MatchedPrimitive is not McpServerTool tool || context.Params?.Arguments is not { } arguments)
        {
            return [];
        }

        // A tool without parameters has no "properties" in its schema.
        bool hasProperties = tool.ProtocolTool.InputSchema.TryGetProperty("properties", out JsonElement properties);

        return [.. arguments.Keys.Where(name => !hasProperties || !properties.TryGetProperty(name, out _))];
    }
}
