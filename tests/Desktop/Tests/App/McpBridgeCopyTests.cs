using System.Text;
using Memoria.ToDo.Desktop.McpBridge;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The bridge's copy in the device folder, through <c>McpBridgeCopy</c>: where the bridge's path is, how a start keeps
/// the copy current without ever overwriting a bridge that may be running (it renames the old copy aside), how renamed
/// copies are cleaned up, how failures are logged, and what an uninstall removes. The file system is the shared
/// in-memory fake, so no file or process is touched.
/// </summary>
[Unit]
public sealed class McpBridgeCopyTests
{
    private const string AppFolder = @"C:\Install\Memoria-ToDo\current";
    private const string Device = @"C:\Device\Memoria-ToDo";

    private static readonly string Shipped = Path.Combine(AppFolder, BridgeExecutable.FileName);
    private static readonly string Copy = Path.Combine(Device, BridgeExecutable.FileName);

    private readonly FakeFileSystem files = new();
    private readonly HookedFileSystem hooked;
    private readonly InMemoryLogSink log = new();
    private readonly FakeBridgeProcesses processes = new();
    private readonly List<string> writes = [];
    private readonly List<(string Source, string Target)> moves = [];

    public McpBridgeCopyTests()
    {
        hooked = new HookedFileSystem(files)
        {
            OnWrite = (_, path) => writes.Add(path),
            MoveFailure = (source, target) =>
            {
                moves.Add((source, target));
                return MoveFails?.Invoke(source, target);
            },
        };
    }

    private Func<string, string, Exception?>? MoveFails { get; set; }

    [Unit]
    public sealed class BridgePath
    {
        [Fact]
        public void Is_the_copy_in_the_device_folder_for_an_installed_app()
        {
            Assert.Equal(Path.Combine(Device, "memoria-todo-mcp-bridge.exe"), McpBridgeCopy.BridgePath(AppFolder, Device, isInstalled: true));
        }

        [Fact]
        public void Is_the_bridge_beside_the_app_for_a_build_folder_copy_of_the_app()
        {
            Assert.Equal(Shipped, McpBridgeCopy.BridgePath(AppFolder, Device, isInstalled: false));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public void Refuses_a_blank_or_missing_device_folder_for_an_installed_app(string? blank)
        {
            Assert.ThrowsAny<ArgumentException>(() => McpBridgeCopy.BridgePath(AppFolder, blank!, isInstalled: true));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        [InlineData(null)]
        public void Refuses_a_blank_or_missing_app_folder_for_a_build_folder_copy(string? blank)
        {
            Assert.ThrowsAny<ArgumentException>(() => McpBridgeCopy.BridgePath(blank!, Device, isInstalled: false));
        }
    }

    [Unit]
    public sealed class Sync
    {
        private readonly McpBridgeCopyTests t = new();

        [Fact]
        public void Copies_the_shipped_bridge_into_the_device_folder_when_there_is_no_copy_and_leaves_no_staging_file()
        {
            t.Ship("new bridge");

            t.Run();

            Assert.Equal(Bytes("new bridge"), t.files.ReadFile(Copy));
            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            t.log.Events.SingleAt(LogEventLevel.Information, Copy);
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Writes_nothing_and_logs_no_copy_when_the_copy_already_has_the_shipped_bytes()
        {
            t.Ship("same bridge");
            t.files.WriteFile(Copy, Bytes("same bridge"));

            t.Run();

            Assert.Empty(t.writes);
            Assert.Empty(t.moves);
            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            t.log.Events.AssertNothingAtInformationOrAbove();
        }

        [Fact]
        public void Renames_the_old_copy_aside_then_copies_the_new_one_in_and_never_overwrites_the_old_copy()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));

            t.Run();

            Assert.Equal(Bytes("new bridge"), t.files.ReadFile(Copy));
            Assert.DoesNotContain(Copy, t.writes);
            var aside = Assert.Single(t.moves, move => move.Source == Copy);
            Assert.Equal(Device, Path.GetDirectoryName(aside.Target));
            Assert.Matches(@"^memoria-todo-mcp-bridge\..+\.old\.exe$", Path.GetFileName(aside.Target));
            Assert.Contains(t.moves, move => move.Target == Copy && move.Source != Copy);
        }

        [Fact]
        public void Deletes_the_renamed_copy_when_nothing_runs_from_it_and_logs_the_copy_and_the_deletion()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));

            t.Run();

            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            t.log.Events.SingleAt(LogEventLevel.Information, Copy);
            Assert.Single(t.log.Events.At(LogEventLevel.Information, ".old.exe"));
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Keeps_the_new_copy_and_leaves_the_renamed_one_silently_when_a_running_bridge_holds_it()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));
            t.hooked.DeleteFailure = path => path.EndsWith(".old.exe", StringComparison.Ordinal) ? new IOException("In use.") : null;
            t.processes.RunsFrom = path => path.EndsWith(".old.exe", StringComparison.Ordinal);

            t.Run();

            Assert.Equal(Bytes("new bridge"), t.files.ReadFile(Copy));
            var renamed = Assert.Single(t.files.AllFilesUnder(Device), path => path != Copy);
            Assert.EndsWith(".old.exe", renamed);
            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(renamed));
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Deletes_renamed_copies_no_bridge_runs_from_any_more_even_when_the_copy_is_current()
        {
            t.Ship("same bridge");
            t.files.WriteFile(Copy, Bytes("same bridge"));
            var first = Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe");
            var second = Path.Combine(Device, "memoria-todo-mcp-bridge.2.old.exe");
            var unrelated = Path.Combine(Device, "settings.json");
            t.files.WriteFile(first, Bytes("older"));
            t.files.WriteFile(second, Bytes("older still"));
            t.files.WriteFile(unrelated, Bytes("{}"));

            t.Run();

            Assert.False(t.files.FileExists(first));
            Assert.False(t.files.FileExists(second));
            Assert.Equal(Bytes("same bridge"), t.files.ReadFile(Copy));
            Assert.Equal(Bytes("{}"), t.files.ReadFile(unrelated));
            t.log.Events.SingleAt(LogEventLevel.Information, first);
            t.log.Events.SingleAt(LogEventLevel.Information, second);
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Leaves_a_renamed_copy_that_is_still_locked_silently_and_still_deletes_the_others()
        {
            t.Ship("same bridge");
            t.files.WriteFile(Copy, Bytes("same bridge"));
            var locked = Path.Combine(Device, "memoria-todo-mcp-bridge.locked.old.exe");
            var free = Path.Combine(Device, "memoria-todo-mcp-bridge.free.old.exe");
            t.files.WriteFile(locked, Bytes("running"));
            t.files.WriteFile(free, Bytes("idle"));
            t.hooked.DeleteFailure = path => path == locked ? new IOException("In use.") : null;
            t.processes.RunsFrom = path => path == locked;

            t.Run();

            Assert.True(t.files.FileExists(locked));
            Assert.False(t.files.FileExists(free));
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Warns_about_an_idle_renamed_copy_that_cannot_be_deleted_and_still_deletes_the_others()
        {
            t.Ship("same bridge");
            t.files.WriteFile(Copy, Bytes("same bridge"));
            var stuck = Path.Combine(Device, "memoria-todo-mcp-bridge.stuck.old.exe");
            var free = Path.Combine(Device, "memoria-todo-mcp-bridge.free.old.exe");
            t.files.WriteFile(stuck, Bytes("idle"));
            t.files.WriteFile(free, Bytes("idle"));
            t.hooked.DeleteFailure = path => path == stuck ? new UnauthorizedAccessException("Read-only.") : null;

            t.Run();

            Assert.True(t.files.FileExists(stuck));
            Assert.False(t.files.FileExists(free));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Warning);
        }

        [Fact]
        public void Keeps_the_renamed_old_copy_and_logs_an_error_when_the_new_one_cannot_be_moved_in_and_the_old_one_cannot_be_put_back()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));
            t.MoveFails = (source, target) => target == Copy && source != Copy
                ? new IOException("Can't move it in.")
                : null;

            t.Run();

            var renamed = Assert.Single(t.files.AllFilesUnder(Device));
            Assert.EndsWith(".old.exe", renamed);
            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(renamed));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Error);
        }

        [Fact]
        public void Keeps_the_old_copy_and_warns_when_the_new_one_cannot_be_staged()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));
            t.files.FailWritesUnder(Device);

            t.Run();

            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(Copy));
            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Warning);
            Assert.DoesNotContain(t.log.Events, entry => entry.Level >= LogEventLevel.Error);
        }

        [Fact]
        public void Puts_the_old_copy_back_removes_the_staged_one_and_warns_when_the_new_one_cannot_be_moved_in()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));
            t.MoveFails = (source, target) => target == Copy && source != Copy && !source.EndsWith(".old.exe", StringComparison.Ordinal)
                ? new IOException("Can't move it in.")
                : null;

            t.Run();

            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(Copy));
            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Warning);
            Assert.DoesNotContain(t.log.Events, entry => entry.Level >= LogEventLevel.Error);
        }

        [Fact]
        public void Keeps_the_old_copy_and_warns_when_it_cannot_be_renamed_aside()
        {
            t.Ship("new bridge");
            t.files.WriteFile(Copy, Bytes("old bridge"));
            t.MoveFails = (source, _) => source == Copy ? new IOException("Can't rename it.") : null;

            t.Run();

            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(Copy));
            Assert.Equal([Copy], t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Warning);
        }

        [Fact]
        public void Keeps_the_old_copy_and_warns_when_the_shipped_bridge_cannot_be_read()
        {
            t.files.WriteFile(Copy, Bytes("old bridge"));

            t.Run();

            Assert.Equal(Bytes("old bridge"), t.files.ReadFile(Copy));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Warning);
            Assert.DoesNotContain(t.log.Events, entry => entry.Level >= LogEventLevel.Error);
        }

        [Fact]
        public void Logs_an_error_and_does_not_fail_when_there_is_no_copy_and_it_cannot_be_written()
        {
            t.Ship("new bridge");
            t.files.FailWritesUnder(Device);

            t.Run();

            Assert.Empty(t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Error);
        }

        [Fact]
        public void Logs_an_error_and_does_not_fail_when_there_is_no_copy_and_no_shipped_bridge()
        {
            t.Run();

            Assert.Empty(t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level == LogEventLevel.Error);
        }
    }

    [Unit]
    public sealed class Uninstall
    {
        private readonly McpBridgeCopyTests t = new();

        [Fact]
        public void Ends_the_bridges_running_from_the_device_folder_before_it_deletes_anything()
        {
            t.files.WriteFile(Copy, Bytes("bridge"));
            var present = false;
            t.processes.OnStop = () => present = t.files.FileExists(Copy);

            t.Remove();

            Assert.Equal([Device], t.processes.Stopped);
            Assert.True(present, "The copy was deleted before the running bridges were ended.");
        }

        [Fact]
        public void Deletes_the_copy_and_every_renamed_and_staged_copy()
        {
            t.files.WriteFile(Copy, Bytes("bridge"));
            t.files.WriteFile(Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe"), Bytes("old"));
            t.files.WriteFile(Path.Combine(Device, "memoria-todo-mcp-bridge.2.old.exe"), Bytes("older"));
            t.files.WriteFile(Path.Combine(Device, "memoria-todo-mcp-bridge.3.new.exe"), Bytes("staged"));

            t.Remove();

            Assert.Empty(t.files.AllFilesUnder(Device));
            t.log.Events.AssertNoProblems();
        }

        [Fact]
        public void Leaves_every_other_file_in_the_device_folder_alone()
        {
            t.files.WriteFile(Copy, Bytes("bridge"));
            t.files.WriteFile(Path.Combine(Device, "repository-folder.txt"), Bytes(@"C:\Tasks"));
            t.files.WriteFile(Path.Combine(Device, "settings.json"), Bytes("{}"));
            t.files.WriteFile(Path.Combine(Device, "other.old.exe"), Bytes("not ours"));
            t.files.WriteFile(Path.Combine(Device, @"logs\app.log"), Bytes("log line"));

            t.Remove();

            Assert.Equal(
                [
                    Path.Combine(Device, @"logs\app.log"),
                    Path.Combine(Device, "other.old.exe"),
                    Path.Combine(Device, "repository-folder.txt"),
                    Path.Combine(Device, "settings.json"),
                ],
                t.files.AllFilesUnder(Device).Order().ToArray());
        }

        [Fact]
        public void Does_nothing_and_does_not_fail_when_there_is_no_copy()
        {
            t.Remove();

            Assert.Equal([Device], t.processes.Stopped);
            Assert.Empty(t.files.AllFilesUnder(Device));
        }

        [Fact]
        public void Logs_a_problem_and_still_deletes_the_files_when_ending_the_running_bridges_fails()
        {
            t.files.WriteFile(Copy, Bytes("bridge"));
            t.files.WriteFile(Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe"), Bytes("old"));
            t.processes.Failure = new InvalidOperationException("Can't end it.");

            t.Remove();

            Assert.Empty(t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level >= LogEventLevel.Warning);
        }

        [Fact]
        public void Logs_a_problem_and_still_deletes_the_other_files_when_one_file_cannot_be_deleted()
        {
            var stuck = Path.Combine(Device, "memoria-todo-mcp-bridge.1.old.exe");
            t.files.WriteFile(Copy, Bytes("bridge"));
            t.files.WriteFile(stuck, Bytes("running"));
            t.files.WriteFile(Path.Combine(Device, "memoria-todo-mcp-bridge.2.old.exe"), Bytes("idle"));
            t.hooked.DeleteFailure = path => path == stuck ? new IOException("In use.") : null;

            t.Remove();

            Assert.Equal([stuck], t.files.AllFilesUnder(Device));
            Assert.Contains(t.log.Events, entry => entry.Level >= LogEventLevel.Warning);
        }
    }

    private void Ship(string content) => files.WriteFile(Shipped, Bytes(content));

    private void Run() => McpBridgeCopy.Sync(hooked, processes, Shipped, Device, log.CreateLogger());

    private void Remove() => McpBridgeCopy.Uninstall(hooked, processes, Device, log.CreateLogger());

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);

    /// <summary>The bridge processes as the uninstall sees them: it records which folder it was asked to clear.</summary>
    private sealed class FakeBridgeProcesses : IBridgeProcesses
    {
        public List<string> Stopped { get; } = [];

        /// <summary>Runs when the bridges are ended, such as to look at the files at that moment.</summary>
        public Action? OnStop { get; set; }

        /// <summary>The failure that ending the bridges throws, or null.</summary>
        public Exception? Failure { get; set; }

        public void StopRunningFrom(string deviceFolder)
        {
            Stopped.Add(deviceFolder);
            OnStop?.Invoke();
            if (Failure is not null)
                throw Failure;
        }

        /// <summary>Whether a bridge runs from a file; none does by default.</summary>
        public Func<string, bool> RunsFrom { get; set; } = _ => false;

        public bool IsRunning(string filePath) => RunsFrom(filePath);
    }
}
