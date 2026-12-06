using Memoria.ToDo.Desktop.App;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.McpBridge.Tests;

/// <summary>
/// The real <c>memoria-todo-mcp-bridge.exe</c>, as the test build puts it, started the way an assistant starts it, against a real
/// pipe. The bridge only knows the app's own pipe name, so these tests make a pipe of that name and need the real app
/// not to run; they fail with a message that says so when it does. Starting the app is never tried: the bridge never does.
/// </summary>
[Integration]
[Collection(BridgeProcessCollection.Name)]
public class McpBridgeProcessTests
{
    private const string Prefix = "Memoria ToDo's MCP bridge failed:";

    private static string[] LogFiles() => Directory.Exists(AppLog.Folder)
        ? Directory.GetFiles(AppLog.Folder)
            .Select(file => $"{file}|{new FileInfo(file).Length}|{File.GetLastWriteTimeUtc(file):O}")
            .Order()
            .ToArray()
        : [];

    [Fact]
    public async Task Copies_a_request_to_the_apps_pipe_and_the_reply_to_standard_output_unchanged_and_ends_with_zero_when_input_closes()
    {
        await using var server = RealBridge.ServeTheAppsPipe();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(RealBridge.BuiltPath());
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);

            await RealBridge.RelayOnceAsync(bridge, server);
            bridge.StandardInput.Close();

            await RealBridge.ExitsAsync(bridge, 0);
            Assert.Equal(string.Empty, await bridge.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken));
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }

    [Fact]
    public async Task Ignores_any_arguments_it_is_given_such_as_the_old_mcp_switch()
    {
        await using var server = RealBridge.ServeTheAppsPipe();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(RealBridge.BuiltPath(), "--mcp", "extra");
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);

            await RealBridge.RelayOnceAsync(bridge, server);
            bridge.StandardInput.Close();

            await RealBridge.ExitsAsync(bridge, 0);
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }

    [Fact]
    public async Task Ends_with_zero_when_the_app_closes_the_pipe()
    {
        var server = RealBridge.ServeTheAppsPipe();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(RealBridge.BuiltPath());
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);

            await server.DisposeAsync();

            await RealBridge.ExitsAsync(bridge, 0);
        }
        finally
        {
            RealBridge.Stop(bridge);
            await server.DisposeAsync();
        }
    }

    [Fact]
    public async Task Does_not_claim_the_one_instance_while_it_runs()
    {
        await using var server = RealBridge.ServeTheAppsPipe();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(RealBridge.BuiltPath());
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);

            Assert.False(OneInstanceSignal.IsClaimed(OneInstanceSignal.AppSignalName));
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }

    [Fact]
    public async Task Writes_no_log_files()
    {
        await using var server = RealBridge.ServeTheAppsPipe();
        var before = LogFiles();
        var accepted = server.WaitForConnectionAsync(TestContext.Current.CancellationToken);
        var bridge = RealBridge.Start(RealBridge.BuiltPath());
        try
        {
            await accepted.WaitAsync(RealBridge.Limit, TestContext.Current.CancellationToken);
            bridge.StandardInput.Close();
            await RealBridge.ExitsAsync(bridge, 0);

            Assert.Equal(before, LogFiles());
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }

    [Fact]
    public async Task Fails_at_once_with_code_1_and_says_the_app_isnt_running_when_no_pipe_exists_and_never_claims_the_one_instance()
    {
        RealBridge.RequireTheRealAppNotRunning();
        var bridge = RealBridge.Start(RealBridge.BuiltPath());
        try
        {
            await RealBridge.ExitsAsync(bridge, 1);

            var error = await bridge.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            Assert.StartsWith(Prefix, error);
            Assert.Contains("Memoria ToDo isn't running. Start it, then restart this MCP server.", error);
            Assert.Equal(string.Empty, await bridge.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken));
            Assert.False(OneInstanceSignal.IsClaimed(OneInstanceSignal.AppSignalName));
        }
        finally
        {
            RealBridge.Stop(bridge);
        }
    }
}
