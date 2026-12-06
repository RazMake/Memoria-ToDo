namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>The desktop app as the MCP bridge sees it: whether an instance is running now.</summary>
internal interface IBridgeApp
{
    /// <summary>Whether the app's one-instance signal is claimed. Looking never signals the app.</summary>
    bool IsRunning();
}
