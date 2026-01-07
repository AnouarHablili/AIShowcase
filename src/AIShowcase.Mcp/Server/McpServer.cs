using System.Text.Json;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Tools;
using AIShowcase.Mcp.Resources;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Server;

/// <summary>
/// Core MCP server implementation handling JSON-RPC messages.
/// Implements the Model Context Protocol specification.
/// </summary>
public class McpServer
{
    private readonly ILogger<McpServer> _logger;
    private readonly IMcpToolRegistry _toolRegistry;
    private readonly IMcpResourceRegistry _resourceRegistry;
    private readonly McpServerOptions _options;
    private bool _initialized;
    private ClientInfo? _clientInfo;

    public const string ProtocolVersion = "2024-11-05";
    public const string ServerName = "AIShowcase MCP Server";
    public const string ServerVersion = "1.0.0";

    public McpServer(
        ILogger<McpServer> logger,
        IMcpToolRegistry toolRegistry,
        IMcpResourceRegistry resourceRegistry,
        IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _toolRegistry = toolRegistry;
        _resourceRegistry = resourceRegistry;
        _options = options.Value;
    }

    /// <summary>
    /// Process an incoming JSON-RPC request and return a response.
    /// </summary>
    public async Task<McpResponse?> HandleRequestAsync(string jsonMessage, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = JsonSerializer.Deserialize<McpRequest>(jsonMessage, McpSerializer.Options);
            if (request is null)
            {
                return McpResponse.Failure(null, McpErrorCodes.ParseError, "Failed to parse JSON-RPC request");
            }

            _logger.LogDebug("Received MCP request: {Method} (id: {Id})", request.Method, request.Id);

            return request.Method switch
            {
                "initialize" => HandleInitialize(request),
                "initialized" => HandleInitialized(request),
                "ping" => HandlePing(request),
                "tools/list" => HandleListTools(request),
                "tools/call" => await HandleToolCallAsync(request, cancellationToken),
                "resources/list" => HandleListResources(request),
                "resources/templates/list" => HandleListResourceTemplates(request),
                "resources/read" => await HandleReadResourceAsync(request, cancellationToken),
                _ => HandleUnknownMethod(request)
            };
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON parse error");
            return McpResponse.Failure(null, McpErrorCodes.ParseError, $"JSON parse error: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Internal server error processing request");
            return McpResponse.Failure(null, McpErrorCodes.InternalError, $"Internal error: {ex.Message}");
        }
    }

    private McpResponse HandleInitialize(McpRequest request)
    {
        InitializeParams? initParams = null;
        if (request.Params.HasValue)
        {
            initParams = McpSerializer.Deserialize<InitializeParams>(request.Params.Value);
        }

        _clientInfo = initParams?.ClientInfo;
        _logger.LogInformation("MCP client initializing: {ClientName} v{ClientVersion}",
            _clientInfo?.Name ?? "Unknown", _clientInfo?.Version ?? "Unknown");

        var result = new InitializeResult
        {
            ProtocolVersion = ProtocolVersion,
            ServerInfo = new ServerInfo
            {
                Name = ServerName,
                Version = ServerVersion
            },
            Capabilities = new ServerCapabilities
            {
                Tools = new ToolsCapability { ListChanged = true },
                Resources = new ResourcesCapability { Subscribe = true, ListChanged = true },
                Logging = new LoggingCapability()
            },
            Instructions = _options.Instructions ?? "AIShowcase MCP Server provides code context tools for AI assistants."
        };

        return McpResponse.Success(request.Id, result);
    }

    private McpResponse HandleInitialized(McpRequest request)
    {
        _initialized = true;
        _logger.LogInformation("MCP server initialized successfully");
        
        // This is a notification, so we return null (no response expected)
        return null!;
    }

    private McpResponse HandlePing(McpRequest request)
    {
        return McpResponse.Success(request.Id, new { });
    }

    private McpResponse HandleListTools(McpRequest request)
    {
        var tools = _toolRegistry.GetAllTools();
        var result = new ListToolsResult { Tools = tools.ToList() };
        
        _logger.LogDebug("Returning {Count} tools", result.Tools.Count);
        return McpResponse.Success(request.Id, result);
    }

    private async Task<McpResponse> HandleToolCallAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (!request.Params.HasValue)
        {
            return McpResponse.Failure(request.Id, McpErrorCodes.InvalidParams, "Missing tool call parameters");
        }

        var callParams = McpSerializer.Deserialize<ToolCallParams>(request.Params.Value);
        if (callParams is null || string.IsNullOrEmpty(callParams.Name))
        {
            return McpResponse.Failure(request.Id, McpErrorCodes.InvalidParams, "Invalid tool call parameters");
        }

        _logger.LogInformation("Executing tool: {ToolName}", callParams.Name);

        var tool = _toolRegistry.GetTool(callParams.Name);
        if (tool is null)
        {
            return McpResponse.Failure(request.Id, McpErrorCodes.ToolNotFound, $"Tool not found: {callParams.Name}");
        }

        try
        {
            var result = await tool.ExecuteAsync(callParams.Arguments ?? new(), cancellationToken);
            return McpResponse.Success(request.Id, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tool execution failed: {ToolName}", callParams.Name);
            return McpResponse.Success(request.Id, new ToolCallResult
            {
                Content = [McpContent.ErrorContent(ex.Message)],
                IsError = true
            });
        }
    }

    private McpResponse HandleListResources(McpRequest request)
    {
        var resources = _resourceRegistry.GetAllResources();
        var result = new ListResourcesResult { Resources = resources.ToList() };
        
        _logger.LogDebug("Returning {Count} resources", result.Resources.Count);
        return McpResponse.Success(request.Id, result);
    }

    private McpResponse HandleListResourceTemplates(McpRequest request)
    {
        var templates = _resourceRegistry.GetAllResourceTemplates();
        var result = new ListResourceTemplatesResult { ResourceTemplates = templates.ToList() };
        
        return McpResponse.Success(request.Id, result);
    }

    private async Task<McpResponse> HandleReadResourceAsync(McpRequest request, CancellationToken cancellationToken)
    {
        if (!request.Params.HasValue)
        {
            return McpResponse.Failure(request.Id, McpErrorCodes.InvalidParams, "Missing resource parameters");
        }

        var readParams = McpSerializer.Deserialize<ReadResourceParams>(request.Params.Value);
        if (readParams is null || string.IsNullOrEmpty(readParams.Uri))
        {
            return McpResponse.Failure(request.Id, McpErrorCodes.InvalidParams, "Invalid resource URI");
        }

        _logger.LogInformation("Reading resource: {Uri}", readParams.Uri);

        try
        {
            var result = await _resourceRegistry.ReadResourceAsync(readParams.Uri, cancellationToken);
            if (result is null)
            {
                return McpResponse.Failure(request.Id, McpErrorCodes.ResourceNotFound, $"Resource not found: {readParams.Uri}");
            }
            return McpResponse.Success(request.Id, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read resource: {Uri}", readParams.Uri);
            return McpResponse.Failure(request.Id, McpErrorCodes.InternalError, ex.Message);
        }
    }

    private McpResponse HandleUnknownMethod(McpRequest request)
    {
        _logger.LogWarning("Unknown MCP method: {Method}", request.Method);
        return McpResponse.Failure(request.Id, McpErrorCodes.MethodNotFound, $"Unknown method: {request.Method}");
    }

    /// <summary>
    /// Gets the current server status.
    /// </summary>
    public McpServerStatus GetStatus() => new()
    {
        IsInitialized = _initialized,
        ConnectedClient = _clientInfo,
        ToolCount = _toolRegistry.GetAllTools().Count(),
        ResourceCount = _resourceRegistry.GetAllResources().Count()
    };
}

/// <summary>
/// MCP server configuration options.
/// </summary>
public class McpServerOptions
{
    public const string Section = "McpServer";

    /// <summary>
    /// Custom instructions to return during initialization.
    /// </summary>
    public string? Instructions { get; set; }

    /// <summary>
    /// Root path for workspace operations.
    /// </summary>
    public string? WorkspacePath { get; set; }

    /// <summary>
    /// Whether to enable SSE transport.
    /// </summary>
    public bool EnableSse { get; set; } = true;

    /// <summary>
    /// Maximum request size in bytes.
    /// </summary>
    public int MaxRequestSize { get; set; } = 1024 * 1024; // 1MB
}

/// <summary>
/// Current status of the MCP server.
/// </summary>
public record McpServerStatus
{
    public bool IsInitialized { get; init; }
    public ClientInfo? ConnectedClient { get; init; }
    public int ToolCount { get; init; }
    public int ResourceCount { get; init; }
}
