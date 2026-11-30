using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// Shell schedules the periodic sync, <c>memoria-sync</c>, each time the composition root connects it, and the push,
/// <c>memoria-push</c>, when the app's last screen stops while changes wait. A fake scheduler stands for WorkManager.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_scheduling_background_work
{
    private static BackgroundWork[] Pushes(ShellWorld world) => [.. world.Scheduler.Scheduled.Where(work => work.Name == "memoria-push")];

    [Fact]
    public void schedules_the_periodic_sync_every_4_hours_when_connected()
    {
        var world = new ShellWorld();

        var work = Assert.Single(world.Scheduler.Scheduled, work => work.Name == "memoria-sync");
        Assert.Equal(TimeSpan.FromHours(4), work.Every);
    }

    [Fact]
    public void asks_the_periodic_sync_to_need_a_network_and_a_battery_that_is_not_low()
    {
        var world = new ShellWorld();

        var work = Assert.Single(world.Scheduler.Scheduled, work => work.Name == "memoria-sync");
        Assert.True(work.RequiresNetwork);
        Assert.True(work.RequiresBatteryNotLow);
    }

    [Fact]
    public void asks_the_periodic_sync_to_keep_the_schedule_that_already_exists()
    {
        var world = new ShellWorld();

        var work = Assert.Single(world.Scheduler.Scheduled, work => work.Name == "memoria-sync");
        Assert.True(work.KeepsExisting);
    }

    [Fact]
    public void schedules_the_periodic_sync_also_on_a_phone_that_is_not_configured()
    {
        var world = new ShellWorld(configured: false);

        Assert.Single(world.Scheduler.Scheduled, work => work.Name == "memoria-sync");
    }

    [Fact]
    public void schedules_nothing_else_when_connected()
    {
        var world = new ShellWorld();

        Assert.Equal(["memoria-sync"], world.Scheduler.Scheduled.Select(work => work.Name));
    }

    [Fact]
    public void logs_the_periodic_sync_it_scheduled_at_information()
    {
        var world = new ShellWorld();

        world.Log.Events.SingleAt(LogEventLevel.Information, "memoria-sync");
    }

    [Fact]
    public void schedules_nothing_when_an_argument_is_rejected()
    {
        var scheduler = new FakeWorkScheduler();

        Assert.Throws<ArgumentNullException>(() => AppEntry.Connect(
            new CountingTaskViewScreen(),
            null!,
            new CountingConfigureScreen(),
            new FakeSyncService(),
            new FakeTopTasks(),
            "1.4.0",
            new FakeFileSystem(),
            ShellWorld.DeviceFolder,
            new InMemoryLogSink().CreateLogger(),
            new FakeTimeProvider(),
            scheduler,
            new FakePowerState(),
            new FakeGitHub().CreateClient(),
            new FakeApkInstaller(new FakeFileSystem(), ShellWorld.CacheFolder),
            new FakeWidgetDrawer(),
            new FakeMainThread().Post));

        Assert.Empty(scheduler.Scheduled);
    }

    [Fact]
    public void schedules_the_push_when_the_last_screen_stops_while_changes_wait()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(true);

        world.ScreenStops();

        var push = Assert.Single(Pushes(world));
        Assert.Null(push.Every);
        Assert.True(push.RequiresNetwork);
    }

    [Fact]
    public void asks_the_push_to_keep_one_that_is_already_waiting()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(true);

        world.ScreenStops();

        Assert.True(Assert.Single(Pushes(world)).KeepsExisting);
    }

    [Fact]
    public void logs_the_push_it_scheduled_at_information()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(true);

        world.ScreenStops();

        world.Log.Events.SingleAt(LogEventLevel.Information, "memoria-push");
    }

    [Fact]
    public void schedules_no_push_when_the_last_screen_stops_with_nothing_waiting()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(false);

        world.ScreenStops();

        Assert.Empty(Pushes(world));
    }

    [Fact]
    public void asks_sync_whether_changes_wait_when_the_screen_stops_and_not_before()
    {
        var world = new ShellWorld();
        world.ChangesWait(false);
        world.ScreenStarts();
        world.ChangesWait(true);
        Assert.Empty(Pushes(world));

        world.ScreenStops();

        Assert.Single(Pushes(world));
    }

    [Fact]
    public void schedules_nothing_while_the_app_is_in_front_however_often_changes_are_saved()
    {
        var world = new ShellWorld();
        world.ScreenStarts();

        world.ChangesWait(true);
        world.ChangesWait(false);
        world.ChangesWait(true);

        Assert.Empty(Pushes(world));
    }

    [Fact]
    public void schedules_nothing_while_the_user_moves_between_the_apps_screens()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(true);

        // Android starts the next screen before it stops the one in front.
        world.ScreenStarts(ShellWorld.AddActivity);
        world.ScreenStops();

        Assert.Empty(Pushes(world));
    }

    [Fact]
    public void schedules_the_push_when_the_last_of_several_screens_stops()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ScreenStarts(ShellWorld.AddActivity);
        world.ChangesWait(true);
        world.ScreenStops();
        Assert.Empty(Pushes(world));

        world.ScreenStops(ShellWorld.AddActivity);

        Assert.Single(Pushes(world));
    }

    [Fact]
    public void schedules_nothing_when_android_stops_a_screen_to_recreate_it()
    {
        var world = new ShellWorld();
        world.ScreenStarts();
        world.ChangesWait(true);

        world.ScreenStops(recreating: true);
        world.ScreenStarts();

        Assert.Empty(Pushes(world));
    }

    [Fact]
    public void schedules_the_push_again_each_time_the_user_leaves_with_changes_waiting()
    {
        var world = new ShellWorld();
        world.ChangesWait(true);

        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();
        world.ScreenStops();

        Assert.Equal(2, Pushes(world).Length);
    }

    [Fact]
    public void schedules_no_periodic_sync_again_when_the_user_leaves()
    {
        var world = new ShellWorld();
        world.ChangesWait(true);

        world.ScreenStarts();
        world.ScreenStops();

        Assert.Single(world.Scheduler.Scheduled, work => work.Name == "memoria-sync");
    }
}
