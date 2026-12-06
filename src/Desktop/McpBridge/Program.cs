namespace Memoria.ToDo.Desktop.McpBridge;

internal static class Program
{
    // Ignores every argument, such as the old --mcp switch. It has no message pump, so Main blocks on its one task.
    private static int Main() =>
        new McpBridge(new SignalBridgeApp(), new NamedPipeBridgePipe(PipeName.ForCurrentUser()), TimeProvider.System)
            .RunAsync(Console.OpenStandardInput(), Console.OpenStandardOutput(), Console.Error, CancellationToken.None)
            .GetAwaiter().GetResult();
}
