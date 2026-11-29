using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>The step 5 Connect: Task View, Add, Configure, Sync and a logger.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_connecting_to_configure_and_sync
{
    private static readonly CountingTaskViewScreen TaskView = new();
    private static readonly CountingAddScreen Add = new();
    private static readonly CountingConfigureScreen Configure = new();
    private static readonly FakeSyncService Sync = new();
    private static readonly Serilog.ILogger Logger = new InMemoryLogSink().CreateLogger();

    [Fact]
    public void rejects_a_null_task_view()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(null!, Add, Configure, Sync, Logger));
    }

    [Fact]
    public void rejects_a_null_add()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(TaskView, null!, Configure, Sync, Logger));
    }

    [Fact]
    public void rejects_a_null_configure()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(TaskView, Add, null!, Sync, Logger));
    }

    [Fact]
    public void rejects_a_null_sync()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(TaskView, Add, Configure, null!, Logger));
    }

    [Fact]
    public void rejects_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(TaskView, Add, Configure, Sync, null!));
    }

    [Fact]
    public void rejects_a_null_argument_before_starting_sync()
    {
        var sync = new FakeSyncService();

        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(TaskView, null!, Configure, sync, Logger));

        Assert.Equal(0, sync.StartCount);
    }

    [Fact]
    public void starts_sync_once()
    {
        var world = new ShellWorld();

        Assert.Equal(1, world.Sync.StartCount);
    }

    [Fact]
    public async Task starts_sync_only_once_however_the_app_is_used_afterwards()
    {
        var world = new ShellWorld();

        await world.Open();
        await world.Open(AddActionName.Value);
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();

        Assert.Equal(1, world.Sync.StartCount);
    }

    [Fact]
    public async Task listens_for_sync_setup_before_starting_it_so_the_first_notice_is_not_missed()
    {
        // The fake tells its first notice inside Start. A Shell that listened after Start would never see it and
        // would open Configure after 5 seconds, instead of Task View now.
        var world = new ShellWorld(configured: true);

        var opening = world.Open();

        Assert.True(opening.IsCompleted);
        await opening;
        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public void sets_the_swipe_direction_from_configures_phone_settings_at_once_and_on_each_change()
    {
        var configure = new CountingConfigureScreen { Settings = { ResolveSwipesLeft = true } };
        var taskView = new CountingTaskViewScreen();

        AppEntry.Connect(taskView, Add, configure, new FakeSyncService(), Logger);
        Assert.True(taskView.ResolveSwipesLeft);

        configure.Settings.ResolveSwipesLeft = false;
        configure.Settings.Notify();
        Assert.False(taskView.ResolveSwipesLeft);
    }

    [Fact]
    public void a_second_connect_replaces_the_first()
    {
        var first = new ShellWorld();
        var second = new ShellWorld();

        _ = EntryServices.Current.Get().Open(null);

        Assert.Equal(0, first.TaskView.Shown);
        Assert.Equal(1, second.TaskView.Shown);
    }
}
