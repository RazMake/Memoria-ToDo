namespace Memoria.ToDo.Desktop.McpBridge;

/// <summary>The real desktop app check for the bridge, through the shared one-instance signal.</summary>
internal sealed class SignalBridgeApp : IBridgeApp
{
    public bool IsRunning() => OneInstanceSignal.IsClaimed(OneInstanceSignal.AppSignalName);
}
