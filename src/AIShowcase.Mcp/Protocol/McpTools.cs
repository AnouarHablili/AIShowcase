using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIShowcase.Mcp.Protocol;

/// <summary>
/// Represents an MCP tool definition.
/// </summary>
public record McpTool
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("inputSchema")]
    public required McpToolInputSchema InputSchema { get; init; }
}

/// <summary>
/// JSON Schema for tool input parameters.
/// </summary>
public record McpToolInputSchema
{
    [JsonPropertyName("type")]
    public string Type { get; init; } = "object";

    [JsonPropertyName("properties")]
    public Dictionary<string, McpPropertySchema>? Properties { get; init; }

    [JsonPropertyName("required")]
    public List<string>? Required { get; init; }

    [JsonPropertyName("additionalProperties")]
    public bool AdditionalProperties { get; init; } = false;
}

/// <summary>
/// JSON Schema property definition.
/// </summary>
public record McpPropertySchema
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("enum")]
    public List<string>? Enum { get; init; }

    [JsonPropertyName("default")]
    public object? Default { get; init; }

    [JsonPropertyName("items")]
    public McpPropertySchema? Items { get; init; }
}

/// <summary>
/// Tool call request parameters.
/// </summary>
public record ToolCallParams
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("arguments")]
    public Dictionary<string, JsonElement>? Arguments { get; init; }
}

/// <summary>
/// Tool call result.
/// </summary>
public record ToolCallResult
{
    [JsonPropertyName("content")]
    public required List<McpContent> Content { get; init; }

    [JsonPropertyName("isError")]
    public bool IsError { get; init; }
}

/// <summary>
/// Content types returned by tools and resources.
/// </summary>
public record McpContent
{
    [JsonPropertyName("type")]
    public required string Type { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("mimeType")]
    public string? MimeType { get; init; }

    [JsonPropertyName("data")]
    public string? Data { get; init; }

    public static McpContent TextContent(string text) => new()
    {
        Type = "text",
        Text = text
    };

    public static McpContent JsonContent(string json) => new()
    {
        Type = "text",
        Text = json,
        MimeType = "application/json"
    };

    public static McpContent ErrorContent(string error) => new()
    {
        Type = "text",
        Text = $"Error: {error}"
    };
}

/// <summary>
/// List tools response result.
/// </summary>
public record ListToolsResult
{
    [JsonPropertyName("tools")]
    public required List<McpTool> Tools { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}
