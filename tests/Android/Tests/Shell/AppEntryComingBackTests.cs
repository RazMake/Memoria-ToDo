using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// Coming back to the app asks Sync for a pass once the phone is configured. Shell counts the started screens, which
/// Android's activity lifecycle callbacks report through ScreenStarted and ScreenStopped. These tests don't assume
/// whether the very first start after the process begins asks too, so each measures from a count it reads first.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_coming_back_to_the_app
{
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
