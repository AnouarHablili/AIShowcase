using System.Text.Json;
using AIShowcase.Mcp.Protocol;

namespace AIShowcase.Mcp.Tools;

/// <summary>
/// Interface for MCP tool implementations.
/// </summary>
public interface IMcpTool
{
    /// <summary>
    /// Gets the tool definition for MCP protocol.
    /// </summary>
    McpTool GetDefinition();

    /// <summary>
    /// Executes the tool with the given arguments.
    /// </summary>
    Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default);
}

/// <summary>
/// Registry for managing available MCP tools.
/// </summary>
public interface IMcpToolRegistry
{
    /// <summary>
    /// Gets all registered tools.
    /// </summary>
    IEnumerable<McpTool> GetAllTools();

    /// <summary>
    /// Gets a specific tool by name.
    /// </summary>
    IMcpTool? GetTool(string name);

    /// <summary>
    /// Registers a new tool.
    /// </summary>
    void RegisterTool(IMcpTool tool);
}

/// <summary>
/// Default implementation of the tool registry.
/// </summary>
public class McpToolRegistry : IMcpToolRegistry
{
    private readonly Dictionary<string, IMcpTool> _tools = new(StringComparer.OrdinalIgnoreCase);

    public IEnumerable<McpTool> GetAllTools() =>
        _tools.Values.Select(t => t.GetDefinition());

    public IMcpTool? GetTool(string name) =>
        _tools.GetValueOrDefault(name);

    public void RegisterTool(IMcpTool tool)
    {
        var definition = tool.GetDefinition();
        _tools[definition.Name] = tool;
    }
}

/// <summary>
/// Base class for MCP tools with common functionality.
/// </summary>
public abstract class McpToolBase : IMcpTool
{
    public abstract McpTool GetDefinition();
    public abstract Task<ToolCallResult> ExecuteAsync(Dictionary<string, JsonElement> arguments, CancellationToken cancellationToken = default);

    protected static string GetStringArg(Dictionary<string, JsonElement> args, string name, string defaultValue = "")
    {
        if (args.TryGetValue(name, out var element) && element.ValueKind == JsonValueKind.String)
        {
            return element.GetString() ?? defaultValue;
        }
        return defaultValue;
    }

    protected static int GetIntArg(Dictionary<string, JsonElement> args, string name, int defaultValue = 0)
    {
        if (args.TryGetValue(name, out var element))
        {
            if (element.ValueKind == JsonValueKind.Number)
                return element.GetInt32();
            if (element.ValueKind == JsonValueKind.String && int.TryParse(element.GetString(), out var parsed))
                return parsed;
        }
        return defaultValue;
    }

    protected static bool GetBoolArg(Dictionary<string, JsonElement> args, string name, bool defaultValue = false)
    {
        if (args.TryGetValue(name, out var element))
        {
            if (element.ValueKind is JsonValueKind.True or JsonValueKind.False)
                return element.GetBoolean();
        }
        return defaultValue;
    }

    protected static List<string> GetStringArrayArg(Dictionary<string, JsonElement> args, string name)
    {
        if (args.TryGetValue(name, out var element) && element.ValueKind == JsonValueKind.Array)
        {
            return element.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String)
                .Select(e => e.GetString()!)
                .ToList();
        }
        return [];
    }

    protected static ToolCallResult SuccessResult(string text) => new()
    {
        Content = [McpContent.TextContent(text)],
        IsError = false
    };

    protected static ToolCallResult JsonResult(object data) => new()
    {
        Content = [McpContent.JsonContent(JsonSerializer.Serialize(data))],
        IsError = false
    };

    protected static ToolCallResult ErrorResult(string error) => new()
    {
        Content = [McpContent.ErrorContent(error)],
        IsError = true
    };
}
