using System.Text.Json;
using AIShowcase.Mcp.Protocol;
using AIShowcase.Mcp.Server;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AIShowcase.Mcp.Resources;

/// <summary>
/// Provides workspace metadata as MCP resources.
/// Exposes project structure, file listings, and configuration.
/// </summary>
public class WorkspaceResourceProvider : IMcpResourceProvider
{
    private readonly ILogger<WorkspaceResourceProvider> _logger;
    private readonly McpServerOptions _options;

    private const string WorkspaceScheme = "workspace://";

    public WorkspaceResourceProvider(ILogger<WorkspaceResourceProvider> logger, IOptions<McpServerOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public IEnumerable<McpResource> GetResources()
    {
        yield return new McpResource
        {
            Uri = $"{WorkspaceScheme}structure",
            Name = "Workspace Structure",
            Description = "Overview of the workspace directory structure and projects",
            MimeType = "application/json"
        };

        yield return new McpResource
        {
            Uri = $"{WorkspaceScheme}projects",
            Name = "Project List",
            Description = "List of all .csproj projects in the workspace",
            MimeType = "application/json"
        };

        yield return new McpResource
        {
            Uri = $"{WorkspaceScheme}summary",
            Name = "Workspace Summary",
            Description = "High-level summary of the workspace including stats and technologies",
            MimeType = "application/json"
        };
    }

    public IEnumerable<McpResourceTemplate> GetResourceTemplates()
    {
        yield return new McpResourceTemplate
        {
            UriTemplate = $"{WorkspaceScheme}project/{{projectName}}",
            Name = "Project Details",
            Description = "Detailed information about a specific project",
            MimeType = "application/json"
        };

        yield return new McpResourceTemplate
        {
            UriTemplate = $"{WorkspaceScheme}directory/{{path}}",
            Name = "Directory Listing",
            Description = "List files in a specific directory",
            MimeType = "application/json"
        };
    }

    public bool CanHandle(string uri) => uri.StartsWith(WorkspaceScheme, StringComparison.OrdinalIgnoreCase);

    public async Task<ReadResourceResult?> ReadResourceAsync(string uri, CancellationToken cancellationToken = default)
    {
        if (!CanHandle(uri))
            return null;

        var path = uri[WorkspaceScheme.Length..];
        var basePath = _options.WorkspacePath ?? Directory.GetCurrentDirectory();

        try
        {
            return path switch
            {
                "structure" => await GetWorkspaceStructureAsync(basePath, cancellationToken),
                "projects" => await GetProjectsAsync(basePath, cancellationToken),
                "summary" => await GetWorkspaceSummaryAsync(basePath, cancellationToken),
                _ when path.StartsWith("project/") => await GetProjectDetailsAsync(basePath, path[8..], cancellationToken),
                _ when path.StartsWith("directory/") => await GetDirectoryListingAsync(basePath, path[10..], cancellationToken),
                _ => null
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to read workspace resource: {Uri}", uri);
            return null;
        }
    }

    private Task<ReadResourceResult> GetWorkspaceStructureAsync(string basePath, CancellationToken cancellationToken)
    {
        var structure = new WorkspaceStructure
        {
            RootPath = basePath,
            Name = Path.GetFileName(basePath),
            Directories = GetTopLevelDirectories(basePath),
            Solutions = Directory.GetFiles(basePath, "*.sln").Select(Path.GetFileName).ToList()!,
            TotalFiles = Directory.EnumerateFiles(basePath, "*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                AttributesToSkip = FileAttributes.Hidden | FileAttributes.System
            }).Count(f => !IsExcludedPath(f))
        };

        var json = JsonSerializer.Serialize(structure, new JsonSerializerOptions { WriteIndented = true });
        return Task.FromResult(new ReadResourceResult
        {
            Contents = [ResourceContent.JsonResource($"{WorkspaceScheme}structure", json)]
        });
    }

    private Task<ReadResourceResult> GetProjectsAsync(string basePath, CancellationToken cancellationToken)
    {
        var projects = Directory.EnumerateFiles(basePath, "*.csproj", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        })
        .Where(f => !IsExcludedPath(f))
        .Select(f => new ProjectInfo
        {
            Name = Path.GetFileNameWithoutExtension(f),
            Path = Path.GetRelativePath(basePath, f).Replace('\\', '/'),
            Directory = Path.GetRelativePath(basePath, Path.GetDirectoryName(f)!).Replace('\\', '/')
        })
        .ToList();

        var json = JsonSerializer.Serialize(new { Projects = projects }, new JsonSerializerOptions { WriteIndented = true });
        return Task.FromResult(new ReadResourceResult
        {
            Contents = [ResourceContent.JsonResource($"{WorkspaceScheme}projects", json)]
        });
    }

    private async Task<ReadResourceResult> GetWorkspaceSummaryAsync(string basePath, CancellationToken cancellationToken)
    {
        var csFiles = Directory.EnumerateFiles(basePath, "*.cs", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        }).Where(f => !IsExcludedPath(f)).ToList();

        var razorFiles = Directory.EnumerateFiles(basePath, "*.razor", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        }).Where(f => !IsExcludedPath(f)).ToList();

        var projects = Directory.EnumerateFiles(basePath, "*.csproj", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        }).Where(f => !IsExcludedPath(f)).ToList();

        // Detect technologies
        var technologies = new List<string>();
        if (razorFiles.Count > 0) technologies.Add("Blazor");
        if (projects.Any(p => File.ReadAllText(p).Contains("Microsoft.NET.Sdk.Web"))) technologies.Add("ASP.NET Core");
        if (csFiles.Count > 0) technologies.Add("C#");
        if (Directory.Exists(Path.Combine(basePath, "tests"))) technologies.Add("Unit Tests");

        var summary = new WorkspaceSummary
        {
            Name = Path.GetFileName(basePath),
            ProjectCount = projects.Count,
            CSharpFileCount = csFiles.Count,
            RazorFileCount = razorFiles.Count,
            Technologies = technologies,
            HasSolution = Directory.GetFiles(basePath, "*.sln").Length > 0,
            EstimatedLinesOfCode = await EstimateLinesOfCodeAsync(csFiles.Take(100), cancellationToken)
        };

        var json = JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true });
        return new ReadResourceResult
        {
            Contents = [ResourceContent.JsonResource($"{WorkspaceScheme}summary", json)]
        };
    }

    private async Task<ReadResourceResult?> GetProjectDetailsAsync(string basePath, string projectName, CancellationToken cancellationToken)
    {
        var projectFile = Directory.EnumerateFiles(basePath, $"{projectName}.csproj", new EnumerationOptions
        {
            RecurseSubdirectories = true,
            IgnoreInaccessible = true
        }).FirstOrDefault();

        if (projectFile is null)
            return null;

        var projectDir = Path.GetDirectoryName(projectFile)!;
        var content = await File.ReadAllTextAsync(projectFile, cancellationToken);

        var details = new ProjectDetails
        {
            Name = projectName,
            Path = Path.GetRelativePath(basePath, projectFile).Replace('\\', '/'),
            TargetFramework = ExtractElement(content, "TargetFramework"),
            OutputType = ExtractElement(content, "OutputType") ?? "Library",
            Files = Directory.EnumerateFiles(projectDir, "*.*", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true
            })
            .Where(f => !IsExcludedPath(f))
            .Select(f => Path.GetRelativePath(projectDir, f).Replace('\\', '/'))
            .Where(f => !f.StartsWith("obj/") && !f.StartsWith("bin/"))
            .ToList(),
            PackageReferences = ExtractPackageReferences(content)
        };

        var json = JsonSerializer.Serialize(details, new JsonSerializerOptions { WriteIndented = true });
        return new ReadResourceResult
        {
            Contents = [ResourceContent.JsonResource($"{WorkspaceScheme}project/{projectName}", json)]
        };
    }

    private Task<ReadResourceResult?> GetDirectoryListingAsync(string basePath, string relativePath, CancellationToken cancellationToken)
    {
        var fullPath = Path.GetFullPath(Path.Combine(basePath, relativePath));
        
        if (!fullPath.StartsWith(basePath, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(fullPath))
            return Task.FromResult<ReadResourceResult?>(null);

        var listing = new DirectoryListing
        {
            Path = relativePath,
            Directories = Directory.GetDirectories(fullPath)
                .Where(d => !IsExcludedPath(d))
                .Select(d => Path.GetFileName(d))
                .ToList(),
            Files = Directory.GetFiles(fullPath)
                .Select(f => new FileEntry
                {
                    Name = Path.GetFileName(f),
                    Extension = Path.GetExtension(f),
                    Size = new FileInfo(f).Length
                })
                .ToList()
        };

        var json = JsonSerializer.Serialize(listing, new JsonSerializerOptions { WriteIndented = true });
        return Task.FromResult<ReadResourceResult?>(new ReadResourceResult
        {
            Contents = [ResourceContent.JsonResource($"{WorkspaceScheme}directory/{relativePath}", json)]
        });
    }

    private List<string> GetTopLevelDirectories(string basePath)
    {
        return Directory.GetDirectories(basePath)
            .Where(d => !IsExcludedPath(d))
            .Select(d => Path.GetFileName(d))
            .ToList();
    }

    private static bool IsExcludedPath(string path)
    {
        var excludedDirs = new[] { "bin", "obj", ".git", ".vs", "node_modules", ".idea" };
        return excludedDirs.Any(dir =>
            path.Contains($"{Path.DirectorySeparatorChar}{dir}{Path.DirectorySeparatorChar}") ||
            path.Contains($"/{dir}/") ||
            path.EndsWith($"{Path.DirectorySeparatorChar}{dir}") ||
            path.EndsWith($"/{dir}"));
    }

    private static string? ExtractElement(string xml, string elementName)
    {
        var startTag = $"<{elementName}>";
        var endTag = $"</{elementName}>";
        var startIndex = xml.IndexOf(startTag, StringComparison.OrdinalIgnoreCase);
        if (startIndex < 0) return null;
        startIndex += startTag.Length;
        var endIndex = xml.IndexOf(endTag, startIndex, StringComparison.OrdinalIgnoreCase);
        if (endIndex < 0) return null;
        return xml[startIndex..endIndex].Trim();
    }

    private static List<string> ExtractPackageReferences(string xml)
    {
        var packages = new List<string>();
        var pattern = @"<PackageReference\s+Include=""([^""]+)""";
        foreach (System.Text.RegularExpressions.Match match in System.Text.RegularExpressions.Regex.Matches(xml, pattern))
        {
            packages.Add(match.Groups[1].Value);
        }
        return packages;
    }

    private static async Task<int> EstimateLinesOfCodeAsync(IEnumerable<string> files, CancellationToken cancellationToken)
    {
        var total = 0;
        foreach (var file in files)
        {
            try
            {
                var lines = await File.ReadAllLinesAsync(file, cancellationToken);
                total += lines.Count(l => !string.IsNullOrWhiteSpace(l) && !l.TrimStart().StartsWith("//"));
            }
            catch { /* Ignore inaccessible files */ }
        }
        return total;
    }
}

// DTOs for resource responses
public record WorkspaceStructure
{
    public required string RootPath { get; init; }
    public required string Name { get; init; }
    public required List<string> Directories { get; init; }
    public required List<string> Solutions { get; init; }
    public int TotalFiles { get; init; }
}

public record ProjectInfo
{
    public required string Name { get; init; }
    public required string Path { get; init; }
    public required string Directory { get; init; }
}

public record WorkspaceSummary
{
    public required string Name { get; init; }
    public int ProjectCount { get; init; }
    public int CSharpFileCount { get; init; }
    public int RazorFileCount { get; init; }
    public required List<string> Technologies { get; init; }
    public bool HasSolution { get; init; }
    public int EstimatedLinesOfCode { get; init; }
}

public record ProjectDetails
{
    public required string Name { get; init; }
    public required string Path { get; init; }
    public string? TargetFramework { get; init; }
    public required string OutputType { get; init; }
    public required List<string> Files { get; init; }
    public required List<string> PackageReferences { get; init; }
}

public record DirectoryListing
{
    public required string Path { get; init; }
    public required List<string> Directories { get; init; }
    public required List<FileEntry> Files { get; init; }
}

public record FileEntry
{
    public required string Name { get; init; }
    public required string Extension { get; init; }
    public long Size { get; init; }
}
