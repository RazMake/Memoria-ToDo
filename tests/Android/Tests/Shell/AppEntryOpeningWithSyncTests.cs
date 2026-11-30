using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>Opening the app waits for Sync's first setup notice, then leads to Task View or Configure.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_opening_the_app_after_sync_tells_whether_the_phone_is_configured
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task opens_task_view_and_not_configure_when_the_phone_is_configured()
    {
        var world = new ShellWorld(configured: true);

        await world.Open();

        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
        Assert.Equal(0, world.Add.Shown);
    }

    [Fact]
    public async Task opens_configure_and_not_task_view_when_the_phone_is_not_configured()
    {
        var world = new ShellWorld(configured: false);

        await world.Open();

        Assert.Equal(1, world.Configure.Shown);
        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Add.Shown);
    }

    [Fact]
    public async Task opens_task_view_for_an_action_it_does_not_know()
    {
        var world = new ShellWorld(configured: true);

        await world.Open("android.intent.action.MAIN");

        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Add.Shown);
    }

    [Fact]
    public async Task opens_nothing_until_sync_has_told_then_opens_task_view_when_it_says_configured()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);

        var opening = world.Open();

        Assert.False(opening.IsCompleted);
        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);

        world.SetupChanges(configured: true);
        await opening.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public async Task opens_nothing_until_sync_has_told_then_opens_configure_when_it_says_not_configured()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);

        var opening = world.Open();

        Assert.False(opening.IsCompleted);
        world.SetupChanges(configured: false);
        await opening.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.Configure.Shown);
        Assert.Equal(0, world.TaskView.Shown);
    }

    [Fact]
    public async Task opens_configure_and_logs_a_warning_when_no_notice_comes_within_5_seconds()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        var opening = world.Open();
        await world.Time.WaitForActiveTimerAsync();

        world.Time.Advance(Wait - TimeSpan.FromMilliseconds(1));
        Assert.False(opening.IsCompleted);
        Assert.Equal(0, world.Configure.Shown);
        world.Log.Events.AssertNoProblems();

        world.Time.Advance(TimeSpan.FromMilliseconds(1));
        await opening.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.Configure.Shown);
        Assert.Equal(0, world.TaskView.Shown);
        Assert.Single(world.Log.Events, entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task logs_no_warning_when_the_notice_comes_in_time()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        var opening = world.Open();
        await world.Time.WaitForActiveTimerAsync();

        world.Time.Advance(TimeSpan.FromSeconds(4));
        world.SetupChanges(configured: true);
        await opening.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        world.Time.Advance(TimeSpan.FromSeconds(10));

        world.Log.Events.AssertNoProblems();
        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public async Task does_not_wait_on_a_later_open_once_sync_has_told()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        world.SetupChanges(configured: true);
        await world.Open();

        var second = world.Open();

        Assert.True(second.IsCompleted);
        await second;
        Assert.Equal(2, world.TaskView.Shown);
        Assert.Equal(0, world.Time.ActiveTimerCount);
    }

    [Fact]
    public async Task a_later_open_follows_whether_the_phone_is_configured_at_that_time()
    {
        var world = new ShellWorld(configured: true);
        await world.Open();
        world.SetupChanges(configured: false);

        var second = world.Open();

        Assert.True(second.IsCompleted);
        await second;
        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(1, world.Configure.Shown);
    }

    [Fact]
    public async Task logs_one_information_entry_naming_the_way_in()
    {
        var world = new ShellWorld(configured: true);
        var logged = world.Log.Events.Count;

        await world.Open();

        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Information);
        world.Log.Events.SingleAt(LogEventLevel.Information, "Opening the app");
    }

    [Fact]
    public async Task logs_the_way_in_once_when_it_leads_to_configure_too()
    {
        var world = new ShellWorld(configured: false);
        var logged = world.Log.Events.Count;

        await world.Open();

        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Information);
        world.Log.Events.SingleAt(LogEventLevel.Information, "Opening the app");
    }
}
