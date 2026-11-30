using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// Which rows the home-screen widget shows, and when it is drawn again. It always has an Add button, so a draw is a list of
/// the open tasks to show beside it; an empty list is the Add button alone. A fake drawer stands for Android's RemoteViews.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class HomeWidget_choosing_the_rows
{
    private static ShellWorld WorldWithTasks(int count, bool configured = true)
    {
        var world = new ShellWorld(configured);
        world.TopTasks.Tasks.AddRange(Enumerable.Range(1, count).Select(FakeTopTasks.Sample));
        return world;
    }

    [Fact]
    public void shows_the_first_5_open_tasks_in_rank_order()
    {
        var world = WorldWithTasks(7);

        world.Widget.Redraw();

        Assert.Equal(5, world.TopTasks.LastCount);
        Assert.Equal(Enumerable.Range(1, 5).Select(FakeTopTasks.Sample), world.Drawer.Last);
    }

    [Fact]
    public void shows_the_tasks_with_the_titles_the_task_list_gives()
    {
        var world = new ShellWorld();
        world.TopTasks.Tasks.Add(new TopTask("t1", "Call Ana"));

        world.Widget.Redraw();

        var task = Assert.Single(world.Drawer.Last);
        Assert.Equal("t1", task.Id);
        Assert.Equal("Call Ana", task.Title);
    }

    [Fact]
    public void shows_fewer_rows_when_there_are_fewer_open_tasks()
    {
        var world = WorldWithTasks(2);

        world.Widget.Redraw();

        Assert.Equal(2, world.Drawer.Last.Count);
    }

    [Fact]
    public void shows_only_the_add_button_when_there_are_no_open_tasks()
    {
        var world = WorldWithTasks(0);

        world.Widget.Redraw();

        Assert.Empty(world.Drawer.Last);
    }

    [Fact]
    public void shows_only_the_add_button_and_reads_no_tasks_until_the_phone_is_configured()
    {
        var world = WorldWithTasks(3, configured: false);

        world.Widget.Redraw();

        Assert.Empty(world.Drawer.Last);
        Assert.Equal(0, world.TopTasks.Requests);
        world.Log.Events.AssertNoProblems();
    }

    [Fact]
    public void shows_the_tasks_once_the_phone_becomes_configured()
    {
        var world = WorldWithTasks(3, configured: false);
        world.Widget.Redraw();

        world.SetupChanges(configured: true);

        Assert.Equal(3, world.Drawer.Last.Count);
    }

    [Fact]
    public void shows_only_the_add_button_again_when_the_phone_is_no_longer_configured()
    {
        var world = WorldWithTasks(3);
        world.Widget.Redraw();

        world.SetupChanges(configured: false);

        Assert.Empty(world.Drawer.Last);
    }

    [Fact]
    public void shows_only_the_add_button_and_logs_one_warning_when_the_tasks_cannot_be_read()
    {
        var world = WorldWithTasks(3);
        world.TopTasks.Failure = new IOException("The task file is locked.");
        var logged = world.Log.Events.Count;

        world.Widget.Redraw();

        Assert.Empty(world.Drawer.Last);
        var warning = Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
        Assert.True(warning.HasException(world.TopTasks.Failure));
    }

    [Fact]
    public void shows_the_tasks_again_when_they_can_be_read_again()
    {
        var world = WorldWithTasks(3);
        world.TopTasks.Failure = new IOException("The task file is locked.");
        world.Widget.Redraw();

        world.TopTasks.Failure = null;
        world.TopTasks.Raise();

        Assert.Equal(3, world.Drawer.Last.Count);
    }

    [Fact]
    public void draws_again_when_the_top_tasks_change()
    {
        var world = WorldWithTasks(1);
        world.Widget.Redraw();
        var draws = world.Drawer.Draws.Count;

        world.TopTasks.Tasks.Insert(0, new TopTask("new", "A new task"));
        world.TopTasks.Raise();

        Assert.Equal(draws + 1, world.Drawer.Draws.Count);
        Assert.Equal("new", world.Drawer.Last[0].Id);
    }

    [Fact]
    public void draws_again_when_sync_tells_that_setup_changed()
    {
        var world = WorldWithTasks(1);
        world.Widget.Redraw();
        var draws = world.Drawer.Draws.Count;

        world.SetupChanges(configured: true);

        Assert.Equal(draws + 1, world.Drawer.Draws.Count);
    }

    [Fact]
    public void draws_again_when_android_asks_such_as_after_a_restart()
    {
        var world = WorldWithTasks(1);
        var draws = world.Drawer.Draws.Count;

        world.Widget.Redraw();

        Assert.Equal(draws + 1, world.Drawer.Draws.Count);
        Assert.Single(world.Drawer.Last);
    }

    [Fact]
    public void reads_the_top_tasks_again_on_every_draw_so_a_change_shows()
    {
        var world = WorldWithTasks(1);
        world.Widget.Redraw();

        world.TopTasks.Tasks.Clear();
        world.Widget.Redraw();

        Assert.Empty(world.Drawer.Last);
    }
}

/// <summary>The widget's taps come in through Shell's entry screen, and each is logged as a way in.</summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class AppEntry_opening_from_the_widget
{
    [Fact]
    public async Task opens_add_exactly_once_when_the_add_button_is_tapped()
    {
        var world = new ShellWorld();

        await world.Open(WidgetActionName.Add);

        Assert.Equal(1, world.Add.Shown);
        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public async Task opens_add_at_once_even_before_sync_has_told_anything()
    {
        var world = new ShellWorld(holdSyncNotice: true);

        var opening = world.Open(WidgetActionName.Add);

        Assert.True(opening.IsCompleted);
        await opening;
        Assert.Equal(1, world.Add.Shown);
    }

    [Fact]
    public async Task logs_one_information_entry_naming_the_widget_as_the_way_in_for_the_add_button()
    {
        var world = new ShellWorld();
        var logged = world.Log.Events.Count;

        await world.Open(WidgetActionName.Add);

        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Information);
        world.Log.After(logged).SingleAt(LogEventLevel.Information, "widget");
    }

    [Fact]
    public async Task opens_task_view_with_the_task_expanded_when_a_task_row_is_tapped()
    {
        var world = new ShellWorld();

        await world.Open(WidgetActionName.OpenTask, "task-7");

        Assert.Equal(["task-7"], world.TaskView.ShownTaskIds);
        Assert.Equal(0, world.Add.Shown);
        Assert.Equal(0, world.Configure.Shown);
    }

    [Fact]
    public async Task opens_each_tapped_task()
    {
        var world = new ShellWorld();

        await world.Open(WidgetActionName.OpenTask, "task-1");
        await world.Open(WidgetActionName.OpenTask, "task-2");

        Assert.Equal(["task-1", "task-2"], world.TaskView.ShownTaskIds);
    }

    [Fact]
    public async Task logs_one_information_entry_naming_the_widget_as_the_way_in_for_a_task_row()
    {
        var world = new ShellWorld();
        var logged = world.Log.Events.Count;

        await world.Open(WidgetActionName.OpenTask, "task-7");

        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Information);
        world.Log.After(logged).SingleAt(LogEventLevel.Information, "widget");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task rejects_a_task_tap_with_no_task_id_and_opens_nothing(string? taskId)
    {
        var world = new ShellWorld();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => world.Open(WidgetActionName.OpenTask, taskId));

        Assert.Equal(0, world.TaskView.Shown);
        Assert.Equal(0, world.Add.Shown);
    }

    [Fact]
    public async Task does_not_log_the_widget_for_the_app_icon_or_the_app_shortcut()
    {
        var world = new ShellWorld();
        var logged = world.Log.Events.Count;

        await world.Open();
        await world.Open(AddActionName.Value);

        Assert.DoesNotContain(world.Log.After(logged).At(LogEventLevel.Information), entry => entry.Names("widget"));
    }
}
