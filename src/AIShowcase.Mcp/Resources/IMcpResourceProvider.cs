using AIShowcase.Mcp.Protocol;

namespace AIShowcase.Mcp.Resources;

/// <summary>
/// Interface for MCP resource providers.
/// </summary>
public interface IMcpResourceProvider
{
    /// <summary>
    /// Gets static resources provided by this provider.
    /// </summary>
    IEnumerable<McpResource> GetResources();

    /// <summary>
    /// Gets resource templates for dynamic resources.
    /// </summary>
    IEnumerable<McpResourceTemplate> GetResourceTemplates();

    /// <summary>
    /// Checks if this provider can handle the given URI.
    /// </summary>
    bool CanHandle(string uri);

    /// <summary>
    /// Reads the content of a resource.
    /// </summary>
    Task<ReadResourceResult?> ReadResourceAsync(string uri, CancellationToken cancellationToken = default);
}

/// <summary>
/// Registry for managing MCP resources.
/// </summary>
public interface IMcpResourceRegistry
{
    /// <summary>
    /// Gets all available resources.
    /// </summary>
    IEnumerable<McpResource> GetAllResources();

    /// <summary>
    /// Gets all resource templates.
    /// </summary>
    IEnumerable<McpResourceTemplate> GetAllResourceTemplates();

    /// <summary>
    /// Reads a resource by URI.
    /// </summary>
    Task<ReadResourceResult?> ReadResourceAsync(string uri, CancellationToken cancellationToken = default);

    /// <summary>
    /// Registers a resource provider.
    /// </summary>
    void RegisterProvider(IMcpResourceProvider provider);
}

/// <summary>
/// Default implementation of the resource registry.
/// </summary>
public class McpResourceRegistry : IMcpResourceRegistry
{
    private readonly List<IMcpResourceProvider> _providers = [];

    public IEnumerable<McpResource> GetAllResources() =>
        _providers.SelectMany(p => p.GetResources());

    public IEnumerable<McpResourceTemplate> GetAllResourceTemplates() =>
        _providers.SelectMany(p => p.GetResourceTemplates());

    public async Task<ReadResourceResult?> ReadResourceAsync(string uri, CancellationToken cancellationToken = default)
    {
        var provider = _providers.FirstOrDefault(p => p.CanHandle(uri));
        if (provider is null)
            return null;

        return await provider.ReadResourceAsync(uri, cancellationToken);
    }

    public void RegisterProvider(IMcpResourceProvider provider)
    {
        _providers.Add(provider);
    }
}
