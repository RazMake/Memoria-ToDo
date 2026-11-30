using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// The app's first screen start in a process starts Sync, which runs the first pass, so it asks for no pass of its own.
/// After that, coming back to the app asks Sync for a pass once the phone is configured. Shell counts the started
/// screens, which Android's activity lifecycle callbacks report through ScreenStarted and ScreenStopped. A process with
/// no screen never starts Sync.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_coming_back_to_the_app
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void starts_sync_when_the_first_screen_starts_and_asks_for_no_pass_of_its_own(bool configured)
    {
        var world = new ShellWorld(configured: configured);
        Assert.Equal(0, world.Sync.StartCount);

        world.ScreenStarts();

        Assert.Equal(1, world.Sync.StartCount);
        Assert.Equal(0, world.Sync.SyncCount);
    }

    [Fact]
    public void never_starts_sync_again_however_the_screens_come_and_go()
    {
        var world = new ShellWorld(configured: true);

        world.ScreenStarts();
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStops(recreating: true);
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();

        Assert.Equal(1, world.Sync.StartCount);
    }

    [Fact]
    public void asks_for_a_pass_at_the_start_after_the_user_left_and_not_at_the_first_start()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        Assert.Equal(0, world.Sync.SyncCount);
        world.ScreenStops();

        world.ScreenStarts();

        Assert.Equal(1, world.Sync.SyncCount);
        Assert.Equal(1, world.Sync.StartCount);
    }

    [Fact]
    public void asks_for_nothing_when_the_first_screen_is_recreated()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();

        world.ScreenStops(recreating: true);
        world.ScreenStarts();

        Assert.Equal(0, world.Sync.SyncCount);
        Assert.Equal(1, world.Sync.StartCount);
    }

    [Fact]
    public async Task never_starts_sync_in_a_process_that_only_runs_the_periodic_sync()
    {
        var world = new ShellWorld(configured: true);

        await world.Background.RunAsync(BackgroundWork.PeriodicSync, TestContext.Current.CancellationToken).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.Sync.SyncCount);
        Assert.Equal(0, world.Sync.StartCount);
    }

    [Fact]
    public async Task never_starts_sync_in_a_process_that_only_runs_the_push()
    {
        var world = new ShellWorld(configured: true);

        await world.Background.RunAsync(BackgroundWork.Push, TestContext.Current.CancellationToken).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.Sync.SyncCount);
        Assert.Equal(0, world.Sync.StartCount);
    }

    [Fact]
    public async Task asks_for_no_pass_and_never_starts_sync_when_the_periodic_sync_runs_in_battery_saver()
    {
        var world = new ShellWorld(configured: true);
        world.Power.IsBatterySaverOn = true;

        await world.Background.RunAsync(BackgroundWork.PeriodicSync, TestContext.Current.CancellationToken).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(0, world.Sync.SyncCount);
        Assert.Equal(0, world.Sync.StartCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task gives_the_entry_screen_the_setup_notice_with_no_screen_started_and_never_starts_sync(bool configured)
    {
        var world = new ShellWorld(configured: configured);

        var opening = world.Open();

        Assert.True(opening.IsCompleted);
        await opening;
        Assert.Equal(configured ? 1 : 0, world.TaskView.Shown);
        Assert.Equal(configured ? 0 : 1, world.Configure.Shown);
        Assert.Equal(0, world.Sync.StartCount);
    }

    [Fact]
    public void gives_the_widget_the_setup_notice_with_no_screen_started_and_never_starts_sync()
    {
        var world = new ShellWorld(configured: true);

        Assert.Single(world.Drawer.Draws);
        Assert.Equal(0, world.Sync.StartCount);
    }

    [Fact]
    public void asks_sync_for_one_pass_when_the_first_screen_starts_after_none_was_showing()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStops();
        var before = world.Sync.SyncCount;

        world.ScreenStarts();

        Assert.Equal(before + 1, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_a_pass_each_time_the_user_comes_back()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStops();
        var before = world.Sync.SyncCount;

        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();

        Assert.Equal(before + 2, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_nothing_when_android_recreates_a_screen_such_as_after_a_rotation()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();
        var before = world.Sync.SyncCount;

        world.ScreenStops(recreating: true);
        world.ScreenStarts();

        Assert.Equal(before, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_a_pass_when_the_user_leaves_after_a_recreation_and_comes_back()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStops(recreating: true);
        world.ScreenStarts();
        world.ScreenStops();
        var before = world.Sync.SyncCount;

        world.ScreenStarts();

        Assert.Equal(before + 1, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_nothing_while_the_user_moves_between_the_apps_screens()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        var before = world.Sync.SyncCount;

        // Android starts the next screen before it stops the one in front.
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();
        world.ScreenStops();

        Assert.Equal(before, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_a_pass_when_the_user_comes_back_after_moving_between_screens_and_leaving()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStops();
        var before = world.Sync.SyncCount;

        world.ScreenStarts();

        Assert.Equal(before + 1, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_nothing_on_a_phone_that_is_not_configured()
    {
        var world = new ShellWorld(configured: false);

        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();

        Assert.Equal(0, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_a_pass_once_the_phone_has_become_configured_and_not_before()
    {
        var world = new ShellWorld(configured: false);
        world.ScreenStarts();
        world.ScreenStops();
        world.ScreenStarts();
        world.ScreenStops();
        Assert.Equal(0, world.Sync.SyncCount);

        world.SetupChanges(configured: true);
        var before = world.Sync.SyncCount;
        world.ScreenStarts();

        Assert.Equal(before + 1, world.Sync.SyncCount);
    }

    [Fact]
    public void asks_for_nothing_again_once_the_phone_is_no_longer_configured()
    {
        var world = new ShellWorld(configured: true);
        world.ScreenStarts();
        world.ScreenStops();
        world.SetupChanges(configured: false);
        var before = world.Sync.SyncCount;

        world.ScreenStarts();

        Assert.Equal(before, world.Sync.SyncCount);
    }

    [Fact]
    public async Task never_stops_sync_not_when_the_user_leaves_the_app_and_not_for_any_way_in()
    {
        var world = new ShellWorld(configured: true);

        await world.Open();
        world.ScreenStarts();
        world.ScreenStops();
        await world.Open(AddActionName.Value);
        world.ScreenStarts();
        world.ScreenStops();

        Assert.Equal(0, world.Sync.StopCount);
        Assert.Equal(0, world.Sync.DisposeCount);
    }
}
