using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Channels;
using AIShowcase.Mcp.Protocol;
using Microsoft.Extensions.Logging;

namespace AIShowcase.Mcp.Server;

/// <summary>
/// Server-Sent Events (SSE) transport for MCP protocol.
/// Enables real-time bidirectional communication with MCP clients.
/// </summary>
public class McpSseTransport : IAsyncDisposable
{
    private readonly McpServer _server;
    private readonly ILogger<McpSseTransport> _logger;
    private readonly ConcurrentDictionary<string, SseClientConnection> _connections = new();
    private readonly CancellationTokenSource _cts = new();

    public McpSseTransport(McpServer server, ILogger<McpSseTransport> logger)
    {
        _server = server;
        _logger = logger;
    }

    /// <summary>
    /// Registers a new SSE client connection.
    /// </summary>
    public SseClientConnection CreateConnection(string connectionId)
    {
        var connection = new SseClientConnection(connectionId, _logger);
        _connections.TryAdd(connectionId, connection);
        _logger.LogInformation("SSE client connected: {ConnectionId}", connectionId);
        return connection;
    }

    /// <summary>
    /// Removes a client connection.
    /// </summary>
    public void RemoveConnection(string connectionId)
    {
        if (_connections.TryRemove(connectionId, out var connection))
        {
            connection.Dispose();
            _logger.LogInformation("SSE client disconnected: {ConnectionId}", connectionId);
        }
    }

    /// <summary>
    /// Handles an incoming message from a client.
    /// </summary>
    public async Task<string?> HandleMessageAsync(string connectionId, string message, CancellationToken cancellationToken)
    {
        if (!_connections.TryGetValue(connectionId, out var connection))
        {
            _logger.LogWarning("Message from unknown connection: {ConnectionId}", connectionId);
            return null;
        }

        var response = await _server.HandleRequestAsync(message, cancellationToken);
        if (response is null)
        {
            return null; // Notification, no response needed
        }

        var responseJson = McpSerializer.Serialize(response);
        return responseJson;
    }

    /// <summary>
    /// Broadcasts a notification to all connected clients.
    /// </summary>
    public async Task BroadcastNotificationAsync(McpNotification notification)
    {
        var json = McpSerializer.Serialize(notification);
        var tasks = _connections.Values.Select(c => c.SendAsync(json));
        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Gets the number of active connections.
    /// </summary>
    public int ConnectionCount => _connections.Count;

    /// <summary>
    /// Gets all active connection IDs.
    /// </summary>
    public IEnumerable<string> GetConnectionIds() => _connections.Keys;

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();
        foreach (var connection in _connections.Values)
        {
            connection.Dispose();
        }
        _connections.Clear();
        _cts.Dispose();
    }
}

/// <summary>
/// Represents a single SSE client connection.
/// </summary>
public class SseClientConnection : IDisposable
{
    private readonly string _connectionId;
    private readonly ILogger _logger;
    private readonly Channel<string> _messageChannel;
    private bool _disposed;

    public string ConnectionId => _connectionId;
    public DateTime ConnectedAt { get; } = DateTime.UtcNow;

    public SseClientConnection(string connectionId, ILogger logger)
    {
        _connectionId = connectionId;
        _logger = logger;
        _messageChannel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });
    }

    /// <summary>
    /// Sends a message to this client.
    /// </summary>
    public async Task SendAsync(string message)
    {
        if (_disposed) return;
        
        try
        {
            await _messageChannel.Writer.WriteAsync(message);
        }
        catch (ChannelClosedException)
        {
            // Connection was closed
        }
    }

    /// <summary>
    /// Gets the message reader for streaming to the client.
    /// </summary>
    public ChannelReader<string> GetReader() => _messageChannel.Reader;

    /// <summary>
    /// Formats a message for SSE transmission.
    /// </summary>
    public static string FormatSseMessage(string data, string? eventType = null, string? id = null)
    {
        var sb = new System.Text.StringBuilder();
        
        if (!string.IsNullOrEmpty(id))
            sb.AppendLine($"id: {id}");
        
        if (!string.IsNullOrEmpty(eventType))
            sb.AppendLine($"event: {eventType}");
        
        // Split data by newlines and prefix each line
        foreach (var line in data.Split('\n'))
        {
            sb.AppendLine($"data: {line}");
        }
        
        sb.AppendLine(); // Empty line to end message
        return sb.ToString();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _messageChannel.Writer.TryComplete();
    }
}
