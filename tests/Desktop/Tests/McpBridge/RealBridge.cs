using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using Xunit;

namespace Memoria.ToDo.Desktop.McpBridge.Tests;

/// <summary>
/// Helpers for tests that run the real bridge program against the app's real pipe name, which the bridge can't be told
/// to change. Those tests need the real app not to run; they fail with a message that says so when it does.
/// </summary>
internal static class RealBridge
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>The bridge as the test build puts it, beside the test assembly.</summary>
    public static string BuiltPath() => Path.Combine(AppContext.BaseDirectory, BridgeExecutable.FileName);

    /// <summary>Fails with a message that says what to do when the real app runs, since the app's own names are in use.</summary>
    public static void RequireTheRealAppNotRunning() => Assert.False(
        OneInstanceSignal.IsClaimed(OneInstanceSignal.AppSignalName),
        "The real Memoria ToDo app is running. Quit it, then run this test again.");

    /// <summary>Makes the app's pipe, as the app does, so a real bridge can connect to it.</summary>
    public static NamedPipeServerStream ServeTheAppsPipe()
    {
        RequireTheRealAppNotRunning();
        try
        {
            return new NamedPipeServerStream(
                PipeName.ForCurrentUser(), PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        }
        catch (IOException failure)
        {
            throw new Xunit.Sdk.XunitException($"Something already holds the app's pipe name. Quit the real Memoria ToDo app, then run this test again. {failure.Message}");
        }
    }

    /// <summary>Starts the bridge program at <paramref name="path"/> with redirected standard streams.</summary>
    public static Process Start(string path, params string[] arguments)
    {
        var info = new ProcessStartInfo(path)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        foreach (var argument in arguments)
        {
            info.ArgumentList.Add(argument);
        }

        return Process.Start(info)!;
    }

    public static async Task<string> ReadLineFromAsync(Stream stream)
    {
        var bytes = new List<byte>();
        var one = new byte[1];
        while (true)
        {
            var read = await stream.ReadAsync(one, TestContext.Current.CancellationToken).AsTask().WaitAsync(Limit);
            Assert.Equal(1, read);
            bytes.Add(one[0]);
            if (one[0] == (byte)'\n')
            {
                return Encoding.UTF8.GetString(bytes.ToArray());
            }
        }
    }

    /// <summary>Waits until Windows has ended the bridge, so its program file is free, then checks its exit code.</summary>
    public static async Task ExitsAsync(Process bridge, int expectedCode)
    {
        // WaitForExitAsync can return once the exit code is set, while Windows is still ending the process and its program
        // file is still in use. WaitForExit waits for the process handle's signal, which comes only once the process has ended.
        Assert.True(
            await Task.Run(() => bridge.WaitForExit(Limit), TestContext.Current.CancellationToken),
            $"The bridge was still running after {Limit.TotalSeconds:0} seconds.");
        Assert.Equal(expectedCode, bridge.ExitCode);
    }

    public static void Stop(Process bridge)
    {
        if (!bridge.HasExited)
        {
            bridge.Kill(entireProcessTree: true);
        }

        bridge.Dispose();
    }

    /// <summary>One request through the pipe and one reply back, checked byte for byte.</summary>
    public static async Task RelayOnceAsync(Process bridge, NamedPipeServerStream server)
    {
        await bridge.StandardInput.WriteAsync("{\"id\":1,\"text\":\"é ✓\"}\n");
        await bridge.StandardInput.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Equal("{\"id\":1,\"text\":\"é ✓\"}\n", await ReadLineFromAsync(server));

        await server.WriteAsync(Encoding.UTF8.GetBytes("{\"id\":1,\"result\":\"ok ✓\"}\n"), TestContext.Current.CancellationToken);
        await server.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Equal("{\"id\":1,\"result\":\"ok ✓\"}\n", await ReadLineFromAsync(bridge.StandardOutput.BaseStream));
    }
}

/// <summary>The tests that run a real bridge share the app's one pipe name, so they run one after another.</summary>
[CollectionDefinition(Name)]
public sealed class BridgeProcessCollection
{
    public const string Name = "Bridge process";
}
