using System.Text.Json;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Tools;

/// <summary>
/// MCP tool for reading file contents from the workspace.
/// </summary>
public class FileReadTool : McpToolBase
{
    private readonly ILogger<FileReadTool> _logger;
    private readonly McpServerOptions _options;

    private static readonly HashSet<string> s_textExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".csproj", ".sln", ".json", ".xml", ".yaml", ".yml", ".md", ".txt",
        ".razor", ".cshtml", ".html", ".css", ".scss", ".js", ".ts", ".tsx", ".jsx",
        ".config", ".props", ".targets", ".editorconfig", ".gitignore", ".env"
    };

    public FileReadTool(ILogger<FileReadTool> logger, IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public override McpTool GetDefinition() => new()
    {
        Name = "file_read",
        Description = "Read the contents of a file from the workspace. Supports text files including code, config, and documentation.",
        InputSchema = new McpToolInputSchema
        {
            Properties = new Dictionary<string, McpPropertySchema>
            {
                ["path"] = new()
                {
                    Type = "string",
                    Description = "Relative path to the file from workspace root"
                },
                ["startLine"] = new()
                {
                    Type = "integer",
                    Description = "Starting line number (1-based). If specified, only returns lines from this point."
                },
                ["endLine"] = new()
                {
                    Type = "integer",
                    Description = "Ending line number (1-based, inclusive). Use with startLine to read a range."
                },
                ["includeLineNumbers"] = new()
                {
                    Type = "boolean",
                    Description = "Whether to prefix each line with its line number. Default is false."
                }
            },
            Required = ["path"]
        }
    };

    public override async Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default)
    {
        var path = GetStringArg(arguments, "path");
        var startLine = GetIntArg(arguments, "startLine", 0);
        var endLine = GetIntArg(arguments, "endLine", 0);
        var includeLineNumbers = GetBoolArg(arguments, "includeLineNumbers", false);

        if (string.IsNullOrWhiteSpace(path))
        {
            return ErrorResult("Path is required");
        }

        try
        {
            var basePath = _options.WorkspacePath ?? Directory.GetCurrentDirectory();
            var fullPath = Path.GetFullPath(Path.Combine(basePath, path));

            // Security check: ensure path is within workspace
            if (!fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
            {
                return ErrorResult("Access denied: path is outside workspace");
            }

            if (!File.Exists(fullPath))
            {
                return ErrorResult($"File not found: {path}");
            }

            var extension = Path.GetExtension(fullPath);
            if (!s_textExtensions.Contains(extension))
            {
                return ErrorResult($"Unsupported file type: {extension}. Only text files are supported.");
            }

            var fileInfo = new FileInfo(fullPath);
            if (fileInfo.Length > 1024 * 1024) // 1MB limit
            {
                return ErrorResult("File is too large (max 1MB). Use startLine/endLine to read portions.");
            }

            var lines = await File.ReadAllLinesAsync(fullPath, cancellationToken);
            var totalLines = lines.Length;

            // Apply line range if specified
            if (startLine > 0 || endLine > 0)
            {
                var start = Math.Max(1, startLine) - 1; // Convert to 0-based
                var end = endLine > 0 ? Math.Min(endLine, totalLines) : totalLines;
                
                if (start >= totalLines)
                {
                    return ErrorResult($"Start line {startLine} exceeds file length ({totalLines} lines)");
                }

                lines = lines.Skip(start).Take(end - start).ToArray();
                startLine = start + 1; // For line number display
            }
            else
            {
                startLine = 1;
            }

            // Format output
            string content;
            if (includeLineNumbers)
            {
                var formatted = lines.Select((line, i) => $"{startLine + i,4}: {line}");
                content = string.Join(Environment.NewLine, formatted);
            }
            else
            {
                content = string.Join(Environment.NewLine, lines);
            }

            _logger.LogDebug("Read file: {Path} ({Lines} lines)", path, lines.Length);

            var result = new FileReadResult
            {
                Path = path,
                Content = content,
                LineCount = lines.Length,
                TotalLines = totalLines,
                Language = GetLanguage(extension)
            };

            return JsonResult(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read file: {Path}", path);
            return ErrorResult($"Failed to read file: {ex.Message}");
        }
    }

    private static string GetLanguage(string extension) => extension.ToLowerInvariant() switch
    {
        ".cs" => "csharp",
        ".csproj" or ".props" or ".targets" => "xml",
        ".json" => "json",
        ".xml" => "xml",
        ".yaml" or ".yml" => "yaml",
        ".md" => "markdown",
        ".razor" or ".cshtml" => "razor",
        ".html" => "html",
        ".css" or ".scss" => "css",
        ".js" or ".jsx" => "javascript",
        ".ts" or ".tsx" => "typescript",
        _ => "plaintext"
    };
}

public record FileReadResult
{
    public required string Path { get; init; }
    public required string Content { get; init; }
    public int LineCount { get; init; }
    public int TotalLines { get; init; }
    public required string Language { get; init; }
}
