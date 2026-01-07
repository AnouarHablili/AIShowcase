using System.Text.Json;
using System.Text.RegularExpressions;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Tools;

/// <summary>
/// MCP tool for searching code content using text or regex patterns.
/// </summary>
public partial class CodeSearchTool : McpToolBase
{
    private readonly ILogger<CodeSearchTool> _logger;
    private readonly McpServerOptions _options;

    private static readonly HashSet<string> s_searchableExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".csproj", ".sln", ".json", ".xml", ".yaml", ".yml", ".md",
        ".razor", ".cshtml", ".html", ".css", ".js", ".ts"
    };

    public CodeSearchTool(ILogger<CodeSearchTool> logger, IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public override McpTool GetDefinition() => new()
    {
        Name = "code_search",
        Description = "Search for text patterns across code files in the workspace. Supports literal text and regex patterns.",
        InputSchema = new McpToolInputSchema
        {
            Properties = new Dictionary<string, McpPropertySchema>
            {
                ["query"] = new()
                {
                    Type = "string",
                    Description = "Search query - text pattern or regex to find"
                },
                ["directory"] = new()
                {
                    Type = "string",
                    Description = "Directory to search in (relative to workspace). Default is entire workspace."
                },
                ["filePattern"] = new()
                {
                    Type = "string",
                    Description = "File pattern filter (e.g., '*.cs'). Default searches all code files."
                },
                ["isRegex"] = new()
                {
                    Type = "boolean",
                    Description = "Treat query as regex pattern. Default is false (literal search)."
                },
                ["caseSensitive"] = new()
                {
                    Type = "boolean",
                    Description = "Case-sensitive search. Default is false."
                },
                ["contextLines"] = new()
                {
                    Type = "integer",
                    Description = "Number of context lines before and after match. Default is 2."
                },
                ["maxResults"] = new()
                {
                    Type = "integer",
                    Description = "Maximum matches to return. Default is 50."
                }
            },
            Required = ["query"]
        }
    };

    public override async Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default)
    {
        var query = GetStringArg(arguments, "query");
        var directory = GetStringArg(arguments, "directory", "");
        var filePattern = GetStringArg(arguments, "filePattern", "");
        var isRegex = GetBoolArg(arguments, "isRegex", false);
        var caseSensitive = GetBoolArg(arguments, "caseSensitive", false);
        var contextLines = GetIntArg(arguments, "contextLines", 2);
        var maxResults = GetIntArg(arguments, "maxResults", 50);

        if (string.IsNullOrWhiteSpace(query))
        {
            return ErrorResult("Query is required");
        }

        try
        {
            var basePath = _options.WorkspacePath ?? Directory.GetCurrentDirectory();
            var searchPath = string.IsNullOrEmpty(directory)
                ? basePath
                : Path.Combine(basePath, directory);

            if (!Directory.Exists(searchPath))
            {
                return ErrorResult($"Directory not found: {directory}");
            }

            // Build regex pattern
            Regex searchRegex;
            try
            {
                var pattern = isRegex ? query : Regex.Escape(query);
                var options = caseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                searchRegex = new Regex(pattern, options | RegexOptions.Compiled);
            }
            catch (ArgumentException ex)
            {
                return ErrorResult($"Invalid regex pattern: {ex.Message}");
            }

            // Get files to search
            var searchPattern = string.IsNullOrEmpty(filePattern) ? "*.*" : filePattern;
            var files = Directory.EnumerateFiles(searchPath, searchPattern, new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
            })
            .Where(f => s_searchableExtensions.Contains(Path.GetExtension(f)))
            .Where(f => !IsExcluded(f))
            .ToList();

            var matches = new List<SearchMatch>();
            var filesSearched = 0;

            foreach (var file in files)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                if (matches.Count >= maxResults)
                    break;

                filesSearched++;
                var content = await File.ReadAllTextAsync(file, cancellationToken);
                var lines = content.Split('\n');
                var relativePath = Path.GetRelativePath(basePath, file).Replace('\\', '/');

                for (int i = 0; i < lines.Length && matches.Count < maxResults; i++)
                {
                    var line = lines[i];
                    if (searchRegex.IsMatch(line))
                    {
                        // Get context lines
                        var startContext = Math.Max(0, i - contextLines);
                        var endContext = Math.Min(lines.Length - 1, i + contextLines);
                        var context = lines[startContext..(endContext + 1)];

                        matches.Add(new SearchMatch
                        {
                            FilePath = relativePath,
                            Line = i + 1,
                            Column = searchRegex.Match(line).Index + 1,
                            MatchText = line.Trim(),
                            Context = string.Join("\n", context.Select((l, idx) => 
                                $"{startContext + idx + 1,4}: {l}"))
                        });
                    }
                }
            }

            _logger.LogDebug("Code search for '{Query}' found {Count} matches in {Files} files",
                query, matches.Count, filesSearched);

            var result = new CodeSearchResult
            {
                Query = query,
                IsRegex = isRegex,
                CaseSensitive = caseSensitive,
                Matches = matches,
                TotalMatches = matches.Count,
                FilesSearched = filesSearched,
                Truncated = matches.Count >= maxResults
            };

            return JsonResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Code search failed for query: {Query}", query);
            return ErrorResult($"Search failed: {ex.Message}");
        }
    }

    private static bool IsExcluded(string path)
    {
        var excludedDirs = new[] { "bin", "obj", ".git", ".vs", "node_modules", ".idea" };
        return excludedDirs.Any(dir => 
            path.Contains($"{Path.DirectorySeparatorChar}{dir}{Path.DirectorySeparatorChar}") ||
            path.Contains($"/{dir}/"));
    }
}

public record SearchMatch
{
    public required string FilePath { get; init; }
    public int Line { get; init; }
    public int Column { get; init; }
    public required string MatchText { get; init; }
    public required string Context { get; init; }
}

public record CodeSearchResult
{
    public required string Query { get; init; }
    public bool IsRegex { get; init; }
    public bool CaseSensitive { get; init; }
    public required List<SearchMatch> Matches { get; init; }
    public int TotalMatches { get; init; }
    public int FilesSearched { get; init; }
    public bool Truncated { get; init; }
}
