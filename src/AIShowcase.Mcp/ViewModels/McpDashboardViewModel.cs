using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using AIShowcase.Mcp.Tools;
using AIShowcase.Mcp.Resources;

namespace AIShowcase.Mcp.ViewModels;

/// <summary>
/// View model for the MCP Dashboard, providing server status and interactive testing.
/// </summary>
public class McpDashboardViewModel
{
    private readonly McpServer _server;
    private readonly IMcpToolRegistry _toolRegistry;
    private readonly IMcpResourceRegistry _resourceRegistry;
    private readonly McpSseTransport _transport;

    public McpDashboardViewModel(
        McpServer server,
        IMcpToolRegistry toolRegistry,
        IMcpResourceRegistry resourceRegistry,
        McpSseTransport transport)
    {
        _server = server;
        _toolRegistry = toolRegistry;
        _resourceRegistry = resourceRegistry;
        _transport = transport;
    }

    /// <summary>
    /// Gets the current server status.
    /// </summary>
    public McpServerStatus GetStatus() => _server.GetStatus();

    /// <summary>
    /// Gets all registered tools.
    /// </summary>
    public IReadOnlyList<McpTool> GetTools() => _toolRegistry.GetAllTools().ToList();

    /// <summary>
    /// Gets all available resources.
    /// </summary>
    public IReadOnlyList<McpResource> GetResources() => _resourceRegistry.GetAllResources().ToList();

    /// <summary>
    /// Gets all resource templates.
    /// </summary>
    public IReadOnlyList<McpResourceTemplate> GetResourceTemplates() => _resourceRegistry.GetAllResourceTemplates().ToList();

    /// <summary>
    /// Gets the number of active SSE connections.
    /// </summary>
    public int GetActiveConnections() => _transport.ConnectionCount;

    /// <summary>
    /// Sends a test request to the MCP server.
    /// </summary>
    public async Task<McpResponse?> SendTestRequestAsync(string method, string? paramsJson = null, CancellationToken cancellationToken = default)
    {
        object? paramsValue = null;
        if (!string.IsNullOrEmpty(paramsJson))
        {
            paramsValue = System.Text.Json.JsonDocument.Parse(paramsJson).RootElement;
        }

        var request = new
        {
            jsonrpc = "2.0",
            id = Guid.NewGuid().ToString(),
            method,
            @params = paramsValue
        };

        var json = System.Text.Json.JsonSerializer.Serialize(request);
        return await _server.HandleRequestAsync(json, cancellationToken);
    }

    /// <summary>
    /// Executes a tool by name with given arguments.
    /// </summary>
    public async Task<ToolCallResult?> ExecuteToolAsync(string toolName, Dictionary<string, object>? arguments = null, CancellationToken cancellationToken = default)
    {
        var tool = _toolRegistry.GetTool(toolName);
        if (tool is null)
            return null;

        var jsonArgs = new Dictionary<string, System.Text.Json.JsonElement>();
        if (arguments != null)
        {
            foreach (var kvp in arguments)
            {
                var json = System.Text.Json.JsonSerializer.Serialize(kvp.Value);
                jsonArgs[kvp.Key] = System.Text.Json.JsonDocument.Parse(json).RootElement;
            }
        }

        return await tool.ExecuteAsync(jsonArgs, cancellationToken);
    }

    /// <summary>
    /// Reads a resource by URI.
    /// </summary>
    public async Task<ReadResourceResult?> ReadResourceAsync(string uri, CancellationToken cancellationToken = default)
    {
        return await _resourceRegistry.ReadResourceAsync(uri, cancellationToken);
    }

    /// <summary>
    /// Gets server information for display.
    /// </summary>
    public ServerDisplayInfo GetServerInfo() => new()
    {
        Name = McpServer.ServerName,
        Version = McpServer.ServerVersion,
        ProtocolVersion = McpServer.ProtocolVersion,
        ToolCount = GetTools().Count,
        ResourceCount = GetResources().Count,
        TemplateCount = GetResourceTemplates().Count,
        ActiveConnections = GetActiveConnections()
    };
}

public record ServerDisplayInfo
{
    public required string Name { get; init; }
    public required string Version { get; init; }
    public required string ProtocolVersion { get; init; }
    public int ToolCount { get; init; }
    public int ResourceCount { get; init; }
    public int TemplateCount { get; init; }
    public int ActiveConnections { get; init; }
}
