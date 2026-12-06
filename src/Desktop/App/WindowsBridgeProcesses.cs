using System.Diagnostics;
using System.IO;
using Memoria.ToDo.Desktop.McpBridge;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Ends bridge processes by the file they run from, since a running program's file can't be deleted.</summary>
internal sealed class WindowsBridgeProcesses : IBridgeProcesses
{
    private readonly Func<IEnumerable<IProcessHandle>> _processes;
    private readonly TimeProvider _time;
    private readonly TimeSpan _waitBudget;

    public WindowsBridgeProcesses()
        : this(() => Process.GetProcesses().Select(process => (IProcessHandle)new SystemProcessHandle(process)), TimeProvider.System, TimeSpan.FromSeconds(5))
    {
    }

    internal WindowsBridgeProcesses(Func<IEnumerable<IProcessHandle>> processes, TimeProvider time, TimeSpan waitBudget)
    {
        _processes = processes;
        _time = time;
        _waitBudget = waitBudget;
    }

    public bool IsRunning(string filePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var full = Path.GetFullPath(filePath);
        var running = false;
        foreach (var process in _processes())
        {
            using (process)
            {
                running |= process.Id != Environment.ProcessId && string.Equals(process.ExecutablePath, full, StringComparison.OrdinalIgnoreCase);
            }
        }

        return running;
    }

    /// <summary>Asks every bridge to end, past any that refuses, then waits for all against one shared budget; throws listing every bridge that failed.</summary>
    public void StopRunningFrom(string deviceFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deviceFolder);
        var folder = Path.GetFullPath(deviceFolder).TrimEnd(Path.DirectorySeparatorChar);
        var bridges = new List<IProcessHandle>();
        var failures = new List<string>();
        try
        {
            foreach (var process in _processes())
            {
                if (process.Id != Environment.ProcessId && RunsFromCopyIn(process, folder))
                {
                    bridges.Add(process);
                }
                else
                {
                    process.Dispose();
                }
            }

            var asked = bridges.Where(bridge => Kill(bridge, failures)).ToList();
            var deadline = _time.GetUtcNow() + _waitBudget;
            foreach (var bridge in asked)
            {
                WaitForEnd(bridge, deadline, failures);
            }
        }
        finally
        {
            foreach (var bridge in bridges)
            {
                bridge.Dispose();
            }
        }

        if (failures.Count > 0)
        {
            throw new InvalidOperationException("Couldn't end every MCP bridge: " + string.Join(" ", failures));
        }
    }

    private static bool Kill(IProcessHandle bridge, List<string> failures)
    {
        try
        {
            bridge.Kill();
        }
        catch (InvalidOperationException)
        {
            // It ended on its own first.
        }
        catch (Exception failure)
        {
            failures.Add($"Process {bridge.Id} ({bridge.ExecutablePath}) refused to end: {failure.Message}");
            return false;
        }

        return true;
    }

    private void WaitForEnd(IProcessHandle bridge, DateTimeOffset deadline, List<string> failures)
    {
        var remaining = deadline - _time.GetUtcNow();
        var milliseconds = remaining > TimeSpan.Zero ? (int)Math.Ceiling(remaining.TotalMilliseconds) : 0;
        try
        {
            if (!bridge.WaitForExit(milliseconds))
            {
                failures.Add($"Process {bridge.Id} ({bridge.ExecutablePath}) was still running after the {_waitBudget.TotalSeconds:0.#}-second wait.");
            }
        }
        catch (InvalidOperationException)
        {
            // It ended on its own.
        }
        catch (Exception failure)
        {
            failures.Add($"Couldn't wait for process {bridge.Id} ({bridge.ExecutablePath}) to end: {failure.Message}");
        }
    }

    private static bool RunsFromCopyIn(IProcessHandle process, string folder)
    {
        var path = process.ExecutablePath;
        if (path is null || !string.Equals(Path.GetDirectoryName(path), folder, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var name = Path.GetFileName(path);
        return name.Equals(BridgeExecutable.FileName, StringComparison.OrdinalIgnoreCase) || McpBridgeCopy.IsRenamedCopy(name);
    }

    /// <summary>One running process, as far as ending bridges needs it.</summary>
    internal interface IProcessHandle : IDisposable
    {
        int Id { get; }

        /// <summary>The file the process runs from, or null when it can't be read (a system process denies access, and one that just ended has none).</summary>
        string? ExecutablePath { get; }

        void Kill();

        bool WaitForExit(int milliseconds);
    }

    private sealed class SystemProcessHandle(Process process) : IProcessHandle
    {
        public int Id => process.Id;

        public string? ExecutablePath
        {
            get
            {
                try
                {
                    return process.MainModule?.FileName;
                }
                catch (Exception)
                {
                    return null;
                }
            }
        }

        public void Kill() => process.Kill();

        public bool WaitForExit(int milliseconds) => process.WaitForExit(milliseconds);

        public void Dispose() => process.Dispose();
    }
}
