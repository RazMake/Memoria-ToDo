using System.IO;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Handles the legacy <c>--mcp</c> argument on the main app executable after the bridge moved to its own program.</summary>
internal static class LegacyMcpBridge
{
    /// <summary>Writes where to find the new connection lines to <paramref name="error"/> and returns the exit code 1.</summary>
    public static int Run(TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(error);
        error.WriteLine(
            "Memoria ToDo's MCP bridge failed: the MCP bridge moved to its own program, so this setting no longer works. "
            + "Open Memoria ToDo's Configure window, choose Examples in the AI assistants row, and copy the new connection lines into your AI assistant.");
        return 1;
    }
}
