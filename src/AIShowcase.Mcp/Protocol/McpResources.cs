using System.Text.Json.Serialization;

namespace AIShowcase.Mcp.Protocol;

/// <summary>
/// Represents an MCP resource definition.
/// </summary>
public record McpResource
{
    [JsonPropertyName("uri")]
    public required string Uri { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("mimeType")]
    public string? MimeType { get; init; }

    [JsonPropertyName("size")]
    public long? Size { get; init; }
}

/// <summary>
/// Resource template for dynamic resources.
/// </summary>
public record McpResourceTemplate
{
    [JsonPropertyName("uriTemplate")]
    public required string UriTemplate { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("mimeType")]
    public string? MimeType { get; init; }
}

/// <summary>
/// Read resource request parameters.
/// </summary>
public record ReadResourceParams
{
    [JsonPropertyName("uri")]
    public required string Uri { get; init; }
}

/// <summary>
/// Read resource response result.
/// </summary>
public record ReadResourceResult
{
    [JsonPropertyName("contents")]
    public required List<ResourceContent> Contents { get; init; }
}

/// <summary>
/// Resource content with URI reference.
/// </summary>
public record ResourceContent
{
    [JsonPropertyName("uri")]
    public required string Uri { get; init; }

    [JsonPropertyName("mimeType")]
    public string? MimeType { get; init; }

    [JsonPropertyName("text")]
    public string? Text { get; init; }

    [JsonPropertyName("blob")]
    public string? Blob { get; init; }

    public static ResourceContent TextResource(string uri, string text, string? mimeType = null) => new()
    {
        Uri = uri,
        Text = text,
        MimeType = mimeType ?? "text/plain"
    };

    public static ResourceContent JsonResource(string uri, string json) => new()
    {
        Uri = uri,
        Text = json,
        MimeType = "application/json"
    };
}

/// <summary>
/// List resources response result.
/// </summary>
public record ListResourcesResult
{
    [JsonPropertyName("resources")]
    public required List<McpResource> Resources { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}

/// <summary>
/// List resource templates response result.
/// </summary>
public record ListResourceTemplatesResult
{
    [JsonPropertyName("resourceTemplates")]
    public required List<McpResourceTemplate> ResourceTemplates { get; init; }

    [JsonPropertyName("nextCursor")]
    public string? NextCursor { get; init; }
}

/// <summary>
/// Subscribe to resource request parameters.
/// </summary>
public record SubscribeResourceParams
{
    [JsonPropertyName("uri")]
    public required string Uri { get; init; }
}

/// <summary>
/// Resource updated notification parameters.
/// </summary>
public record ResourceUpdatedParams
{
    [JsonPropertyName("uri")]
    public required string Uri { get; init; }
}
