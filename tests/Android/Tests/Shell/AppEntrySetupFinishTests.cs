using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>When setup finishes in a Configure that Shell opened, the first setup ends in Task View.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_finishing_setup_in_configure
{
    [Fact]
    public async Task opens_task_view_when_setup_finishes_while_configure_is_open_because_shell_sent_the_user_there()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        Assert.Equal(0, world.TaskView.Shown);

        world.SetupChanges(configured: true);

        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(1, world.Configure.Shown);
    }

    [Fact]
    public async Task opens_task_view_when_setup_finishes_while_the_configure_shell_sent_the_user_to_is_in_front()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenStops(ShellWorld.EntryActivity);

        world.SetupChanges(configured: true);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task does_not_open_task_view_when_setup_finishes_while_the_configure_shell_sent_the_user_to_is_started_but_paused_under_the_share_sheet_and_opens_it_once_when_it_resumes()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenStops(ShellWorld.EntryActivity);
        world.ScreenPauses(ShellWorld.ConfigureActivity);

        world.SetupChanges(configured: true);
        Assert.Equal(0, world.TaskView.Shown);

        world.ScreenResumes(ShellWorld.ConfigureActivity);
        world.ScreenPauses(ShellWorld.ConfigureActivity);
        world.ScreenResumes(ShellWorld.ConfigureActivity);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task opens_task_view_once_when_setup_finishes_while_the_configure_shell_sent_the_user_to_is_being_recreated_after_a_rotation()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenStops(ShellWorld.EntryActivity);
        world.ScreenLeavesFront(ShellWorld.ConfigureActivity, recreating: true);

        world.SetupChanges(configured: true);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task opens_task_view_when_setup_finishes_after_configure_opened_because_no_notice_came_in_time()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);
        var opening = world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        await world.Time.WaitForActiveTimerAsync();
        world.Time.Advance(TimeSpan.FromSeconds(5));
        await opening.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.Equal(1, world.Configure.Shown);

        world.SetupChanges(configured: true);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task does_not_open_task_view_when_the_user_went_to_add_through_the_app_shortcut_while_setup_ran()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenStops(ShellWorld.EntryActivity);
        await world.Open(AddActionName.Value);
        world.ScreenComesToFront(ShellWorld.AddActivity);
        world.ScreenLeavesFront(ShellWorld.ConfigureActivity);

        world.SetupChanges(configured: true);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);

        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(1, world.Add.Shown);
    }

    [Fact]
    public async Task opens_task_view_once_when_configure_comes_back_in_front_after_setup_finished_while_the_user_was_elsewhere()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();
        world.ScreenStarts(ShellWorld.EntryActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenStops(ShellWorld.EntryActivity);
        world.ScreenLeavesFront(ShellWorld.ConfigureActivity);

        world.SetupChanges(configured: true);
        Assert.Equal(0, world.TaskView.Shown);

        world.ScreenComesToFront(ShellWorld.ConfigureActivity);
        world.ScreenLeavesFront(ShellWorld.ConfigureActivity);
        world.ScreenComesToFront(ShellWorld.ConfigureActivity);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task does_not_open_task_view_while_setup_is_still_unfinished()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();

        world.SetupChanges(configured: false);
        world.SetupChanges(configured: false);

        Assert.Equal(0, world.TaskView.Shown);
    }

    [Fact]
    public async Task opens_task_view_once_for_the_setup_it_sent_the_user_to()
    {
        var world = new ShellWorld(configured: false);
        await world.Open();

        world.SetupChanges(configured: true);
        world.SetupChanges(configured: true);
        world.SetupChanges(configured: false);
        world.SetupChanges(configured: true);

        Assert.Equal(1, world.TaskView.Shown);
    }

    [Fact]
    public async Task does_not_open_task_view_when_the_user_opened_configure_themselves()
    {
        var world = new ShellWorld(configured: true);
        await world.Open();
        Assert.Equal(1, world.TaskView.Shown);

        // The user opened Configure from Task View, forgot the key there, and set the phone up again.
        world.SetupChanges(configured: false);
        world.SetupChanges(configured: true);

        Assert.Equal(1, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public async Task does_not_open_task_view_after_setup_finishes_on_a_phone_opened_through_the_app_shortcut()
    {
        var world = new ShellWorld(configured: false);
        await world.Open(AddActionName.Value);

        world.SetupChanges(configured: true);

        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }
}
