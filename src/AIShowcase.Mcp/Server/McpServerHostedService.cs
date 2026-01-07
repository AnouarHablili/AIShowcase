using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AIShowcase.Mcp.Server;

/// <summary>
/// Background service for managing the MCP server lifecycle.
/// </summary>
public class McpServerHostedService : IHostedService
{
    private readonly McpServer _server;
    private readonly McpSseTransport _transport;
    private readonly ILogger<McpServerHostedService> _logger;

    public McpServerHostedService(
        McpServer server,
        McpSseTransport transport,
        ILogger<McpServerHostedService> logger)
    {
        _server = server;
        _transport = transport;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MCP Server starting - {ServerName} v{Version}",
            McpServer.ServerName, McpServer.ServerVersion);
        
        var status = _server.GetStatus();
        _logger.LogInformation("MCP Server initialized with {ToolCount} tools and {ResourceCount} resources",
            status.ToolCount, status.ResourceCount);
        
        return Task.CompletedTask;
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("MCP Server stopping...");
        await _transport.DisposeAsync();
        _logger.LogInformation("MCP Server stopped");
    }
}
