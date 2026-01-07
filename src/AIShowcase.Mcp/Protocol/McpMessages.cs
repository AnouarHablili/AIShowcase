using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIShowcase.Mcp.Protocol;

/// <summary>
/// JSON-RPC 2.0 request message for MCP protocol.
/// </summary>
public record McpRequest
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; init; } = "2.0";

    [JsonPropertyName("id")]
    public object? Id { get; init; }

    [JsonPropertyName("method")]
    public required string Method { get; init; }

    [JsonPropertyName("params")]
    public JsonElement? Params { get; init; }
}

/// <summary>
/// JSON-RPC 2.0 response message for MCP protocol.
/// </summary>
public record McpResponse
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; init; } = "2.0";

    [JsonPropertyName("id")]
    public object? Id { get; init; }

    [JsonPropertyName("result")]
    public object? Result { get; init; }

    [JsonPropertyName("error")]
    public McpError? Error { get; init; }

    public static McpResponse Success(object? id, object? result) => new()
    {
        Id = id,
        Result = result
    };

    public static McpResponse Failure(object? id, int code, string message, object? data = null) => new()
    {
        Id = id,
        Error = new McpError { Code = code, Message = message, Data = data }
    };
}

/// <summary>
/// JSON-RPC 2.0 error object.
/// </summary>
public record McpError
{
    [JsonPropertyName("code")]
    public int Code { get; init; }

    [JsonPropertyName("message")]
    public required string Message { get; init; }

    [JsonPropertyName("data")]
    public object? Data { get; init; }
}

/// <summary>
/// JSON-RPC 2.0 notification (request without id).
/// </summary>
public record McpNotification
{
    [JsonPropertyName("jsonrpc")]
    public string JsonRpc { get; init; } = "2.0";

    [JsonPropertyName("method")]
    public required string Method { get; init; }

    [JsonPropertyName("params")]
    public object? Params { get; init; }
}

/// <summary>
/// Standard MCP error codes following JSON-RPC 2.0 specification.
/// </summary>
public static class McpErrorCodes
{
    public const int ParseError = -32700;
    public const int InvalidRequest = -32600;
    public const int MethodNotFound = -32601;
    public const int InvalidParams = -32602;
    public const int InternalError = -32603;
    
    // MCP-specific error codes
    public const int ResourceNotFound = -32001;
    public const int ToolNotFound = -32002;
    public const int ToolExecutionError = -32003;
}
