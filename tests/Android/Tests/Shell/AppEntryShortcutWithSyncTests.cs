using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>The app shortcut always opens Add at once, and never waits for Sync.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_opening_from_the_app_shortcut_before_sync_tells
{
    [Fact]
    public void opens_add_at_once_before_sync_has_told_anything()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);

        var opening = world.Open(AddActionName.Value);

        Assert.True(opening.IsCompleted);
        Assert.Equal(1, world.Add.Shown);
        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
        Assert.Equal(0, world.Time.ActiveTimerCount);
    }

    [Fact]
    public async Task opens_add_on_a_phone_that_is_not_configured_without_opening_configure()
    {
        var world = new ShellWorld(configured: false);

        await world.Open(AddActionName.Value);

        Assert.Equal(1, world.Add.Shown);
        Assert.Equal(0, world.Configure.Shown);
        Assert.Equal(0, world.TaskView.Shown);
    }

    [Fact]
    public async Task opens_add_on_a_configured_phone_and_not_task_view()
    {
        var world = new ShellWorld(configured: true);

        await world.Open(AddActionName.Value);

        Assert.Equal(1, world.Add.Shown);
        Assert.Equal(0, world.TaskView.Shown);
    }

    [Fact]
    public async Task logs_one_information_entry_naming_the_app_shortcut_as_the_way_in()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);
        var logged = world.Log.Events.Count;

        await world.Open(AddActionName.Value);

        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Information);
        world.Log.Events.SingleAt(LogEventLevel.Information, "shortcut");
    }

    [Fact]
    public async Task logs_no_warning_when_sync_never_tells()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);

        await world.Open(AddActionName.Value);
        world.Time.Advance(TimeSpan.FromMinutes(1));

        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public async Task opens_add_each_time_the_shortcut_is_used()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);

        await world.Open(AddActionName.Value);
        await world.Open(AddActionName.Value);

        Assert.Equal(2, world.Add.Shown);
    }
}
