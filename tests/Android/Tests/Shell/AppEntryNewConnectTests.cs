using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>What the public Connect of steps 7 and 9 rejects, before it schedules, starts, or draws anything.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_connecting_with_the_top_tasks_the_installed_version_and_the_device_folder
{
    private static readonly CountingTaskViewScreen TaskView = new();
    private static readonly CountingAddScreen Add = new();
    private static readonly CountingConfigureScreen Configure = new();
    private static readonly FakeSyncService Sync = new();
    private static readonly FakeTopTasks TopTasks = new();
    private static readonly FakeFileSystem Files = new();
    private static readonly Serilog.ILogger Logger = new InMemoryLogSink().CreateLogger();

    private static void Connect(
        FakeTopTasks? topTasks, string? installedVersion, FakeFileSystem? files, string? deviceFolder) =>
        AppEntry.Connect(TaskView, Add, Configure, Sync, topTasks!, installedVersion!, files!, deviceFolder!, Logger);

    [Fact]
    public void rejects_null_top_tasks()
    {
        Assert.Throws<ArgumentNullException>(() => Connect(null, "1.4.0", Files, ShellWorld.DeviceFolder));
    }

    [Fact]
    public void rejects_a_null_installed_version()
    {
        Assert.Throws<ArgumentNullException>(() => Connect(TopTasks, null, Files, ShellWorld.DeviceFolder));
    }

    [Fact]
    public void rejects_null_files()
    {
        Assert.Throws<ArgumentNullException>(() => Connect(TopTasks, "1.4.0", null, ShellWorld.DeviceFolder));
    }

    [Fact]
    public void rejects_a_null_device_folder()
    {
        Assert.Throws<ArgumentNullException>(() => Connect(TopTasks, "1.4.0", Files, null));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1.4")]
    [InlineData("1.4.0.1")]
    [InlineData("1.4.x")]
    [InlineData("one.two.three")]
    [InlineData("-1.4.0")]
    [InlineData("1.4.0-beta")]
    public void rejects_an_installed_version_that_is_not_three_whole_numbers(string installedVersion)
    {
        Assert.Throws<ArgumentException>(() => Connect(TopTasks, installedVersion, Files, ShellWorld.DeviceFolder));
    }

    [Theory]
    [InlineData("")]
    [InlineData("device")]
    [InlineData(@"..\device")]
    public void rejects_a_device_folder_that_is_not_a_full_path(string deviceFolder)
    {
        Assert.Throws<ArgumentException>(() => Connect(TopTasks, "1.4.0", Files, deviceFolder));
    }

    [Fact]
    public void accepts_a_version_of_large_whole_numbers()
    {
        // The same rule as the release rule's: three parts of digits, however long.
        var exception = Record.Exception(() => AppEntry.Connect(
            TaskView, Add, Configure, new FakeSyncService(), TopTasks, "10.200.3000", Files, ShellWorld.DeviceFolder, Logger));

        Assert.Null(exception);
    }

    private static (FakeSyncService Sync, FakeWorkScheduler Scheduler, Action Connect) ConnectWith(string installedVersion, string deviceFolder)
    {
        var sync = new FakeSyncService();
        var scheduler = new FakeWorkScheduler();
        return (sync, scheduler, () => AppEntry.Connect(
            TaskView,
            Add,
            Configure,
            sync,
            TopTasks,
            installedVersion,
            Files,
            deviceFolder,
            Logger,
            new FakeTimeProvider(),
            scheduler,
            new FakePowerState(),
            new FakeGitHub().CreateClient(),
            new FakeApkInstaller(Files, ShellWorld.CacheFolder),
            new FakeWidgetDrawer(),
            new FakeMainThread().Post));
    }

    [Fact]
    public void rejects_a_bad_version_before_scheduling_anything_or_starting_sync()
    {
        var (sync, scheduler, connect) = ConnectWith("1.4", ShellWorld.DeviceFolder);

        Assert.Throws<ArgumentException>(connect);

        Assert.Empty(scheduler.Scheduled);
        Assert.Equal(0, sync.LoadSetupCount);
        Assert.Equal(0, sync.StartCount);
    }

    [Fact]
    public void rejects_a_relative_device_folder_before_scheduling_anything_or_starting_sync()
    {
        var (sync, scheduler, connect) = ConnectWith("1.4.0", "device");

        Assert.Throws<ArgumentException>(connect);

        Assert.Empty(scheduler.Scheduled);
        Assert.Equal(0, sync.LoadSetupCount);
        Assert.Equal(0, sync.StartCount);
    }
}
