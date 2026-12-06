using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Desktop.McpBridge.Tests;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Core;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The bridge's copy swapped in while a real bridge runs from it, on real files. Windows lets a running program's file be
/// renamed but not replaced or deleted, so <c>McpBridgeCopy</c> must rename the running copy aside, put the new one in,
/// and delete the renamed copy only once the bridge has ended. The running bridge connects to the app's real pipe name,
/// so this test needs the real app not to run; it fails with a message that says so when it does.
/// </summary>
[Integration]
[Collection(BridgeProcessCollection.Name)]
public sealed class McpBridgeCopyIntegrationTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "Memoria.ToDo.Tests." + Guid.NewGuid().ToString("N"));
    private readonly IFileSystem _files = new LocalFileSystem(new WindowsDirectoryIdentity());

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public async Task Swaps_in_a_new_copy_while_a_bridge_runs_from_the_old_one_and_deletes_the_renamed_copy_once_it_has_ended()
    {
        var shipped = Path.Combine(_root, "shipped", BridgeExecutable.FileName);
        var device = Path.Combine(_root, "device");
        var copy = Path.Combine(device, BridgeExecutable.FileName);
        var built = await File.ReadAllBytesAsync(RealBridge.BuiltPath(), TestContext.Current.CancellationToken);
        byte[] newer = [.. built, 0];
        _files.WriteFile(shipped, built);

        McpBridgeCopy.Sync(_files, new WindowsBridgeProcesses(), shipped, device, Logger.None);
        CopyBridgeCompanions(device);
        Assert.Equal(built, await File.ReadAllBytesAsync(copy, TestContext.Current.CancellationToken));

        await using var server = RealBridge.ServeTheAppsPipe();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(copy);
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);
            await RealBridge.RelayOnceAsync(bridge, server);

            _files.WriteFile(shipped, newer);
            McpBridgeCopy.Sync(_files, new WindowsBridgeProcesses(), shipped, device, Logger.None);

            Assert.Equal(newer, await File.ReadAllBytesAsync(copy, TestContext.Current.CancellationToken));
            var renamed = Assert.Single(Directory.GetFiles(device, "memoria-todo-mcp-bridge.*.old.exe"));
            Assert.Equal(built, await File.ReadAllBytesAsync(renamed, TestContext.Current.CancellationToken));
            await RealBridge.RelayOnceAsync(bridge, server);

            bridge.StandardInput.Close();
            await RealBridge.ExitsAsync(bridge, 0);

            McpBridgeCopy.Sync(_files, new WindowsBridgeProcesses(), shipped, device, Logger.None);

            Assert.Empty(Directory.GetFiles(device, "memoria-todo-mcp-bridge.*.old.exe"));
            Assert.Equal(newer, await File.ReadAllBytesAsync(copy, TestContext.Current.CancellationToken));
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }

    /// <summary>The test build's bridge is a managed program, which needs the files beside its executable; the app copies only the executable.</summary>
    private static void CopyBridgeCompanions(string device)
    {
        foreach (var extension in new[] { ".dll", ".runtimeconfig.json", ".deps.json" })
        {
            var name = "memoria-todo-mcp-bridge" + extension;
            var source = Path.Combine(AppContext.BaseDirectory, name);
            if (File.Exists(source))
            {
                File.Copy(source, Path.Combine(device, name));
            }
        }
    }
}
