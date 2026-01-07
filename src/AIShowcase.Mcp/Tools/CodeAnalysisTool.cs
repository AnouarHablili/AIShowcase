using System.Text.Json;
using System.Text.RegularExpressions;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Tools;

/// <summary>
/// MCP tool for analyzing C# code and extracting symbol information.
/// Provides basic static analysis without requiring a full Roslyn compilation.
/// </summary>
public partial class CodeAnalysisTool : McpToolBase
{
    private readonly ILogger<CodeAnalysisTool> _logger;
    private readonly McpServerOptions _options;

    public CodeAnalysisTool(ILogger<CodeAnalysisTool> logger, IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public override McpTool GetDefinition() => new()
    {
        Name = "code_analysis",
        Description = "Analyze C# code files to extract classes, methods, properties, and other symbols. Useful for understanding code structure.",
        InputSchema = new McpToolInputSchema
        {
            Properties = new Dictionary<string, McpPropertySchema>
            {
                ["path"] = new()
                {
                    Type = "string",
                    Description = "Path to a C# file or directory to analyze"
                },
                ["symbolType"] = new()
                {
                    Type = "string",
                    Description = "Filter by symbol type: 'class', 'interface', 'method', 'property', 'all'",
                    Enum = ["class", "interface", "method", "property", "all"]
                },
                ["includePrivate"] = new()
                {
                    Type = "boolean",
                    Description = "Include private members in the analysis. Default is false."
                }
            },
            Required = ["path"]
        }
    };

    public override async Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default)
    {
        var path = GetStringArg(arguments, "path");
        var symbolType = GetStringArg(arguments, "symbolType", "all");
        var includePrivate = GetBoolArg(arguments, "includePrivate", false);

        if (string.IsNullOrWhiteSpace(path))
        {
            return ErrorResult("Path is required");
        }

        try
        {
            var basePath = _options.WorkspacePath ?? Directory.GetCurrentDirectory();
            var fullPath = Path.GetFullPath(Path.Combine(basePath, path));

            if (!fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
            {
                return ErrorResult("Access denied: path is outside workspace");
            }

            List<string> files;
            if (Directory.Exists(fullPath))
            {
                files = Directory.GetFiles(fullPath, "*.cs", SearchOption.AllDirectories)
                    .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                               !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
                    .Take(50) // Limit files to analyze
                    .ToList();
            }
            else if (File.Exists(fullPath) && fullPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                files = [fullPath];
            }
            else
            {
                return ErrorResult($"Path not found or not a C# file/directory: {path}");
            }

            var allSymbols = new List<CodeSymbol>();

            foreach (var file in files)
            {
                var content = await File.ReadAllTextAsync(file, cancellationToken);
                var relativePath = Path.GetRelativePath(basePath, file).Replace('\\', '/');
                var symbols = ExtractSymbols(content, relativePath, symbolType, includePrivate);
                allSymbols.AddRange(symbols);
            }

            _logger.LogDebug("Analyzed {FileCount} files, found {SymbolCount} symbols", files.Count, allSymbols.Count);

            var result = new CodeAnalysisResult
            {
                Path = path,
                FilesAnalyzed = files.Count,
                Symbols = allSymbols.Take(200).ToList(), // Limit output size
                TotalSymbols = allSymbols.Count,
                Truncated = allSymbols.Count > 200
            };

            return JsonResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Code analysis failed for: {Path}", path);
            return ErrorResult($"Analysis failed: {ex.Message}");
        }
    }

    private List<CodeSymbol> ExtractSymbols(string content, string filePath, string symbolType, bool includePrivate)
    {
        var symbols = new List<CodeSymbol>();
        var lines = content.Split('\n');

        // Extract namespace
        var namespaceMatch = NamespaceRegex().Match(content);
        var currentNamespace = namespaceMatch.Success ? namespaceMatch.Groups[1].Value : "";

        for (int i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            var lineNumber = i + 1;

            // Skip if private and not including private members
            if (!includePrivate && line.Contains("private "))
                continue;

            // Classes
            if (symbolType is "all" or "class")
            {
                var classMatch = ClassRegex().Match(line);
                if (classMatch.Success)
                {
                    symbols.Add(new CodeSymbol
                    {
                        Name = classMatch.Groups[2].Value,
                        Type = "class",
                        Modifier = classMatch.Groups[1].Value.Trim(),
                        FilePath = filePath,
                        Line = lineNumber,
                        Namespace = currentNamespace
                    });
                }
            }

            // Interfaces
            if (symbolType is "all" or "interface")
            {
                var interfaceMatch = InterfaceRegex().Match(line);
                if (interfaceMatch.Success)
                {
                    symbols.Add(new CodeSymbol
                    {
                        Name = interfaceMatch.Groups[2].Value,
                        Type = "interface",
                        Modifier = interfaceMatch.Groups[1].Value.Trim(),
                        FilePath = filePath,
                        Line = lineNumber,
                        Namespace = currentNamespace
                    });
                }
            }

            // Methods
            if (symbolType is "all" or "method")
            {
                var methodMatch = MethodRegex().Match(line);
                if (methodMatch.Success && !line.Contains("=>") && !line.TrimEnd().EndsWith(";"))
                {
                    symbols.Add(new CodeSymbol
                    {
                        Name = methodMatch.Groups[3].Value,
                        Type = "method",
                        Modifier = methodMatch.Groups[1].Value.Trim(),
                        ReturnType = methodMatch.Groups[2].Value,
                        FilePath = filePath,
                        Line = lineNumber,
                        Namespace = currentNamespace
                    });
                }
            }

            // Properties
            if (symbolType is "all" or "property")
            {
                var propertyMatch = PropertyRegex().Match(line);
                if (propertyMatch.Success)
                {
                    symbols.Add(new CodeSymbol
                    {
                        Name = propertyMatch.Groups[3].Value,
                        Type = "property",
                        Modifier = propertyMatch.Groups[1].Value.Trim(),
                        ReturnType = propertyMatch.Groups[2].Value,
                        FilePath = filePath,
                        Line = lineNumber,
                        Namespace = currentNamespace
                    });
                }
            }
        }

        return symbols;
    }

    [GeneratedRegex(@"namespace\s+([\w.]+)", RegexOptions.Compiled)]
    private static partial Regex NamespaceRegex();

    [GeneratedRegex(@"(public|internal|private|protected)?\s*(static\s+)?(partial\s+)?class\s+(\w+)", RegexOptions.Compiled)]
    private static partial Regex ClassRegex();

    [GeneratedRegex(@"(public|internal|private|protected)?\s*interface\s+(\w+)", RegexOptions.Compiled)]
    private static partial Regex InterfaceRegex();

    [GeneratedRegex(@"(public|internal|private|protected|virtual|override|async|static|\s)+\s*([\w<>,\s\[\]?]+)\s+(\w+)\s*\(", RegexOptions.Compiled)]
    private static partial Regex MethodRegex();

    [GeneratedRegex(@"(public|internal|private|protected|virtual|override|required|\s)+\s*([\w<>,\s\[\]?]+)\s+(\w+)\s*\{\s*get", RegexOptions.Compiled)]
    private static partial Regex PropertyRegex();
}

public record CodeSymbol
{
    public required string Name { get; init; }
    public required string Type { get; init; }
    public string? Modifier { get; init; }
    public string? ReturnType { get; init; }
    public required string FilePath { get; init; }
    public int Line { get; init; }
    public string? Namespace { get; init; }
}

public record CodeAnalysisResult
{
    public required string Path { get; init; }
    public int FilesAnalyzed { get; init; }
    public required List<CodeSymbol> Symbols { get; init; }
    public int TotalSymbols { get; init; }
    public bool Truncated { get; init; }
}
