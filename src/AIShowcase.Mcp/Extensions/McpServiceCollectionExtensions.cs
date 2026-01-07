using AIShowcase.Mcp.Resources;
using AIShowcase.Mcp.Server;
using AIShowcase.Mcp.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AIShowcase.Mcp.Extensions;

/// <summary>
/// Extension methods for registering MCP services.
/// </summary>
public static class McpServiceCollectionExtensions
{
    /// <summary>
    /// Adds MCP server services to the service collection.
    /// </summary>
    public static IServiceCollection AddMcpServer(this IServiceCollection services, IConfiguration configuration)
    {
        // Configure options
        services.Configure<McpServerOptions>(configuration.GetSection(McpServerOptions.Section));

        // Register core services
        services.AddSingleton<IMcpToolRegistry, McpToolRegistry>();
        services.AddSingleton<IMcpResourceRegistry, McpResourceRegistry>();
        services.AddSingleton<McpServer>();
        services.AddSingleton<McpSseTransport>();

        // Register built-in tools
        services.AddSingleton<IMcpTool, FileSearchTool>();
        services.AddSingleton<IMcpTool, FileReadTool>();
        services.AddSingleton<IMcpTool, CodeAnalysisTool>();
        services.AddSingleton<IMcpTool, CodeSearchTool>();

        // Register built-in resource providers
        services.AddSingleton<IMcpResourceProvider, WorkspaceResourceProvider>();

        // Register hosted service for lifecycle management
        services.AddHostedService<McpServerHostedService>();

        return services;
    }

    /// <summary>
    /// Builds and initializes the MCP server registries.
    /// Call this during application startup after services are built.
    /// </summary>
    public static IServiceProvider InitializeMcpServer(this IServiceProvider serviceProvider)
    {
        // Initialize tool registry
        var toolRegistry = serviceProvider.GetRequiredService<IMcpToolRegistry>();
        var tools = serviceProvider.GetServices<IMcpTool>();
        foreach (var tool in tools)
        {
            toolRegistry.RegisterTool(tool);
        }

        // Initialize resource registry
        var resourceRegistry = serviceProvider.GetRequiredService<IMcpResourceRegistry>();
        var resourceProviders = serviceProvider.GetServices<IMcpResourceProvider>();
        foreach (var provider in resourceProviders)
        {
            resourceRegistry.RegisterProvider(provider);
        }

        return serviceProvider;
    }
}
