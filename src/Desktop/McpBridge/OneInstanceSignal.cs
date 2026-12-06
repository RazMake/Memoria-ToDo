namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>
/// The desktop app's one-instance Windows semaphore name and read-only check, shared by the desktop app and its MCP bridge.
/// </summary>
public static class OneInstanceSignal
{
    /// <summary>The app's own signal name: the product name, so every copy counts as the same app.</summary>
    public static string AppSignalName { get; } = $"{BridgeAppName.Value}.OneInstance";

    /// <summary>The <c>Local\</c>-scoped Windows semaphore name for <paramref name="signalName"/>.</summary>
    public static string ScopedName(string signalName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(signalName);
        return $@"Local\{signalName}";
    }

    /// <summary>Whether an instance holds the claim of <paramref name="signalName"/> now. Looking never takes the claim or signals the instance.</summary>
    public static bool IsClaimed(string signalName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(signalName);
        try
        {
            Semaphore.OpenExisting(ScopedName(signalName)).Dispose();
            return true;
        }
        catch (WaitHandleCannotBeOpenedException)
        {
            return false;
        }
    }
}
