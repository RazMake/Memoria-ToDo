using System.ComponentModel;
using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// How <c>WindowsBridgeProcesses</c> ends the bridges running from the device folder and finds out whether a file is in use:
/// it asks every bridge to end even when one refuses, waits for all of them against one shared budget, and reports every
/// failure together. The processes are fakes and the clock is the shared fake, so no process is touched and nothing waits.
/// </summary>
[Unit]
public sealed class WindowsBridgeProcessesTests
{
    private const string Device = @"C:\Device\Memoria-ToDo";

    private static readonly string Bridge = Path.Combine(Device, BridgeExecutable.FileName);

    private readonly FakeTimeProvider time = new();
    private readonly List<WindowsBridgeProcesses.IProcessHandle> running = [];

    private WindowsBridgeProcesses Processes() => new(() => running, time, TimeSpan.FromSeconds(5));

    [Unit]
    public sealed class StopRunningFrom
    {
        private readonly WindowsBridgeProcessesTests t = new();

        [Fact]
        public void Keeps_ending_the_next_bridge_and_reports_the_failure_when_one_refuses_to_end()
        {
            var refusing = new FakeProcess(1001, Bridge) { KillFailure = new Win32Exception("Access is denied.") };
            var other = new FakeProcess(1002, Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe"));
            t.running.AddRange([refusing, other]);

            var failure = Assert.Throws<InvalidOperationException>(() => t.Processes().StopRunningFrom(Device));

            Assert.True(other.Killed);
            Assert.Contains("1001", failure.Message);
            Assert.Contains(Bridge, failure.Message);
            Assert.DoesNotContain("1002", failure.Message);
            Assert.All(t.running.Cast<FakeProcess>(), process => Assert.True(process.Disposed));
        }

        [Fact]
        public void Shares_one_wait_budget_between_the_bridges()
        {
            var first = new FakeProcess(1001, Bridge) { OnWait = _ => t.time.Advance(TimeSpan.FromSeconds(3)) };
            var second = new FakeProcess(1002, Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe")) { OnWait = _ => t.time.Advance(TimeSpan.FromSeconds(3)) };
            var third = new FakeProcess(1003, Path.Combine(Device, "memoria-todo-mcp-bridge.2.old.exe"));
            t.running.AddRange([first, second, third]);

            t.Processes().StopRunningFrom(Device);

            Assert.Equal([5000], first.Waits);
            Assert.Equal([2000], second.Waits);
            Assert.Equal([0], third.Waits);
        }

        [Fact]
        public void Reports_a_bridge_that_is_still_running_after_the_wait()
        {
            var stubborn = new FakeProcess(1001, Bridge) { Exits = false };
            t.running.Add(stubborn);

            var failure = Assert.Throws<InvalidOperationException>(() => t.Processes().StopRunningFrom(Device));

            Assert.Contains("1001", failure.Message);
            Assert.Contains("still running", failure.Message);
            Assert.True(stubborn.Disposed);
        }

        [Fact]
        public void Does_not_treat_a_bridge_that_ended_on_its_own_as_a_failure()
        {
            var gone = new FakeProcess(1001, Bridge) { KillFailure = new InvalidOperationException("No process.") };
            t.running.Add(gone);

            t.Processes().StopRunningFrom(Device);

            Assert.True(gone.Disposed);
        }

        [Fact]
        public void Leaves_processes_from_other_folders_and_with_other_names_alone_and_disposes_them()
        {
            var elsewhere = new FakeProcess(1001, @"C:\Other\memoria-todo-mcp-bridge.exe");
            var otherName = new FakeProcess(1002, Path.Combine(Device, "notepad.exe"));
            var unreadable = new FakeProcess(1003, null);
            t.running.AddRange([elsewhere, otherName, unreadable]);

            t.Processes().StopRunningFrom(Device);

            Assert.All(t.running.Cast<FakeProcess>(), process =>
            {
                Assert.False(process.Killed);
                Assert.True(process.Disposed);
            });
        }
    }

    [Unit]
    public sealed class IsRunning
    {
        private readonly WindowsBridgeProcessesTests t = new();

        [Fact]
        public void Finds_a_process_running_from_the_exact_file_ignoring_case()
        {
            var process = new FakeProcess(1001, Path.Combine(Device, "Memoria-ToDo-MCP-Bridge.1.OLD.exe"));
            t.running.Add(process);

            Assert.True(t.Processes().IsRunning(Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe")));
            Assert.True(process.Disposed);
        }

        [Fact]
        public void Ignores_processes_from_other_folders_and_with_other_names()
        {
            var elsewhere = new FakeProcess(1001, @"C:\Other\memoria-todo-mcp-bridge.exe");
            var sibling = new FakeProcess(1002, Path.Combine(Device, "memoria-todo-mcp-bridge.2.old.exe"));
            t.running.AddRange([elsewhere, sibling]);

            Assert.False(t.Processes().IsRunning(Bridge));
            Assert.True(elsewhere.Disposed);
            Assert.True(sibling.Disposed);
        }
    }

    private sealed class FakeProcess(int id, string? path) : WindowsBridgeProcesses.IProcessHandle
    {
        public int Id => id;

        public string? ExecutablePath => path;

        public Exception? KillFailure { get; init; }

        public bool Exits { get; init; } = true;

        /// <summary>Runs when the process is waited for, such as to move the clock on.</summary>
        public Action<int>? OnWait { get; init; }

        public bool Killed { get; private set; }

        public bool Disposed { get; private set; }

        public List<int> Waits { get; } = [];

        public void Kill()
        {
            if (KillFailure is not null)
                throw KillFailure;
            Killed = true;
        }

        public bool WaitForExit(int milliseconds)
        {
            Waits.Add(milliseconds);
            OnWait?.Invoke(milliseconds);
            return Exits;
        }

        public void Dispose() => Disposed = true;
    }
}
