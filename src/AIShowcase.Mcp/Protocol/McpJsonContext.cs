using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIShowcase.Mcp.Protocol;

/// <summary>
/// JSON serialization context for MCP protocol messages.
/// Source generators for AOT compatibility.
/// </summary>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false)]
[JsonSerializable(typeof(McpRequest))]
[JsonSerializable(typeof(McpResponse))]
[JsonSerializable(typeof(McpNotification))]
[JsonSerializable(typeof(McpError))]
[JsonSerializable(typeof(InitializeParams))]
[JsonSerializable(typeof(InitializeResult))]
[JsonSerializable(typeof(ServerCapabilities))]
[JsonSerializable(typeof(ServerInfo))]
[JsonSerializable(typeof(ClientCapabilities))]
[JsonSerializable(typeof(ClientInfo))]
[JsonSerializable(typeof(McpTool))]
[JsonSerializable(typeof(ListToolsResult))]
[JsonSerializable(typeof(ToolCallParams))]
[JsonSerializable(typeof(ToolCallResult))]
[JsonSerializable(typeof(McpContent))]
[JsonSerializable(typeof(McpResource))]
[JsonSerializable(typeof(McpResourceTemplate))]
[JsonSerializable(typeof(ListResourcesResult))]
[JsonSerializable(typeof(ListResourceTemplatesResult))]
[JsonSerializable(typeof(ReadResourceParams))]
[JsonSerializable(typeof(ReadResourceResult))]
[JsonSerializable(typeof(ResourceContent))]
[JsonSerializable(typeof(Dictionary<string, object>))]
[JsonSerializable(typeof(List<McpTool>))]
[JsonSerializable(typeof(List<McpResource>))]
[JsonSerializable(typeof(List<McpContent>))]
[JsonSerializable(typeof(List<ResourceContent>))]
[JsonSerializable(typeof(JsonElement))]
public partial class McpJsonContext : JsonSerializerContext
{
}

/// <summary>
/// Helper class for MCP JSON serialization.
/// </summary>
public static class McpSerializer
{
    private static readonly JsonSerializerOptions s_options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false,
        TypeInfoResolver = McpJsonContext.Default
    };

    public static string Serialize<T>(T value) =>
        JsonSerializer.Serialize(value, s_options);

    public static T? Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, s_options);

    public static T? Deserialize<T>(JsonElement element) =>
        element.Deserialize<T>(s_options);

    public static JsonSerializerOptions Options => s_options;
}
