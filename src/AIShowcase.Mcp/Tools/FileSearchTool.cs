using System.Text.Json;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Tools;

/// <summary>
/// MCP tool for searching files in the workspace.
/// </summary>
public class FileSearchTool : McpToolBase
{
    private readonly ILogger<FileSearchTool> _logger;
    private readonly McpServerOptions _options;

    public FileSearchTool(ILogger<FileSearchTool> logger, IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public override McpTool GetDefinition() => new()
    {
        Name = "file_search",
        Description = "Search for files in the workspace by name pattern or extension. Returns matching file paths.",
        InputSchema = new McpToolInputSchema
        {
            Properties = new Dictionary<string, McpPropertySchema>
            {
                ["pattern"] = new()
                {
                    Type = "string",
                    Description = "File name pattern to search for (e.g., '*.cs', 'Program', 'Controller')"
                },
                ["directory"] = new()
                {
                    Type = "string",
                    Description = "Subdirectory to search in (relative to workspace root). Default is root."
                },
                ["maxResults"] = new()
                {
                    Type = "integer",
                    Description = "Maximum number of results to return. Default is 50."
                },
                ["includeHidden"] = new()
                {
                    Type = "boolean",
                    Description = "Whether to include hidden files/directories. Default is false."
                }
            },
            Required = ["pattern"]
        }
    };

    public override Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default)
    {
        var pattern = GetStringArg(arguments, "pattern");
        var directory = GetStringArg(arguments, "directory", "");
        var maxResults = GetIntArg(arguments, "maxResults", 50);
        var includeHidden = GetBoolArg(arguments, "includeHidden", false);

        if (string.IsNullOrWhiteSpace(pattern))
        {
            return Task.FromResult(ErrorResult("Pattern is required"));
        }

        try
        {
            var basePath = _options.WorkspacePath ?? Directory.GetCurrentDirectory();
            var searchPath = string.IsNullOrEmpty(directory) 
                ? basePath 
                : Path.Combine(basePath, directory);

            if (!Directory.Exists(searchPath))
            {
                return Task.FromResult(ErrorResult($"Directory not found: {directory}"));
            }

            // Determine search pattern
            var searchPattern = pattern.Contains('*') || pattern.Contains('?') 
                ? pattern 
                : $"*{pattern}*";

            var options = new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = includeHidden 
                    ? FileAttributes.System 
                    : FileAttributes.Hidden | FileAttributes.System
            };

            var files = Directory.EnumerateFiles(searchPath, searchPattern, options)
                .Where(f => !IsExcluded(f))
                .Take(maxResults)
                .Select(f => Path.GetRelativePath(basePath, f).Replace('\\', '/'))
                .ToList();

            _logger.LogDebug("File search for '{Pattern}' found {Count} files", pattern, files.Count);

            var result = new FileSearchResult
            {
                Pattern = pattern,
                Directory = directory,
                Files = files,
                TotalFound = files.Count,
                Truncated = files.Count >= maxResults
            };

            return Task.FromResult(JsonResult(result));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File search failed for pattern: {Pattern}", pattern);
            return Task.FromResult(ErrorResult($"Search failed: {ex.Message}"));
        }
    }

    private static bool IsExcluded(string path)
    {
        var excludedDirs = new[] { "bin", "obj", ".git", ".vs", "node_modules", ".idea" };
        return excludedDirs.Any(dir => path.Contains($"{Path.DirectorySeparatorChar}{dir}{Path.DirectorySeparatorChar}") ||
                                       path.Contains($"/{dir}/"));
    }
}

public record FileSearchResult
{
    public required string Pattern { get; init; }
    public required string Directory { get; init; }
    public required List<string> Files { get; init; }
    public int TotalFound { get; init; }
    public bool Truncated { get; init; }
}
