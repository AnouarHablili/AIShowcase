using System.Text.Json.Serialization;

namespace AIShowcase.Mcp.Protocol;

/// <summary>
/// Server capabilities advertised during initialization.
/// </summary>
public record ServerCapabilities
{
    [JsonPropertyName("tools")]
    public ToolsCapability? Tools { get; init; }

    [JsonPropertyName("resources")]
    public ResourcesCapability? Resources { get; init; }

    [JsonPropertyName("prompts")]
    public PromptsCapability? Prompts { get; init; }

    [JsonPropertyName("logging")]
    public LoggingCapability? Logging { get; init; }
}

public record ToolsCapability
{
    [JsonPropertyName("listChanged")]
    public bool ListChanged { get; init; }
}

public record ResourcesCapability
{
    [JsonPropertyName("subscribe")]
    public bool Subscribe { get; init; }

    [JsonPropertyName("listChanged")]
    public bool ListChanged { get; init; }
}

public record PromptsCapability
{
    [JsonPropertyName("listChanged")]
    public bool ListChanged { get; init; }
}

public record LoggingCapability;

/// <summary>
/// Server information returned during initialization.
/// </summary>
public record ServerInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("version")]
    public required string Version { get; init; }
}

/// <summary>
/// Client capabilities received during initialization.
/// </summary>
public record ClientCapabilities
{
    [JsonPropertyName("roots")]
    public RootsCapability? Roots { get; init; }

    [JsonPropertyName("sampling")]
    public SamplingCapability? Sampling { get; init; }

    [JsonPropertyName("experimental")]
    public Dictionary<string, object>? Experimental { get; init; }
}

public record RootsCapability
{
    [JsonPropertyName("listChanged")]
    public bool ListChanged { get; init; }
}

public record SamplingCapability;

/// <summary>
/// Client information received during initialization.
/// </summary>
public record ClientInfo
{
    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("version")]
    public required string Version { get; init; }
}

/// <summary>
/// Initialize request parameters.
/// </summary>
public record InitializeParams
{
    [JsonPropertyName("protocolVersion")]
    public required string ProtocolVersion { get; init; }

    [JsonPropertyName("capabilities")]
    public required ClientCapabilities Capabilities { get; init; }

    [JsonPropertyName("clientInfo")]
    public required ClientInfo ClientInfo { get; init; }
}

/// <summary>
/// Initialize response result.
/// </summary>
public record InitializeResult
{
    [JsonPropertyName("protocolVersion")]
    public required string ProtocolVersion { get; init; }

    [JsonPropertyName("capabilities")]
    public required ServerCapabilities Capabilities { get; init; }

    [JsonPropertyName("serverInfo")]
    public required ServerInfo ServerInfo { get; init; }

    [JsonPropertyName("instructions")]
    public string? Instructions { get; init; }
}
