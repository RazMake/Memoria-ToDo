using Memoria.ToDo.Android.Fakes;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>Showing a named task goes through the static <see cref="TaskViewServices"/>, so these tests run in its collection.</summary>
[Unit]
[Collection(TaskViewServicesCollection.Name)]
public sealed class TaskViewScreen_showing_a_named_task
{
    private const string TaskViewActivity = "memoria.todo.tasklist.TaskViewActivity";

    private readonly TaskViewTestServices _services = new();
    private readonly RecordingScreenOpener _opener = new();
    private readonly ITaskViewScreen _screen;
    private readonly TaskViewModel _model;

    public TaskViewScreen_showing_a_named_task()
    {
        _screen = _services.Screen(opener: _opener);
        _model = TaskViewServices.Current.Get().Model;
    }

    private void StartTaskView() => _model.Start(action => action(), false);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void rejects_a_missing_task_id(string? taskId)
    {
        Assert.Throws<ArgumentException>(() => _screen.Show(taskId!));
    }

    [Fact]
    public void opens_the_task_view_activity_once()
    {
        var task = _services.Add("Find me");

        _screen.Show(task.Id);

        Assert.Equal([TaskViewActivity], _opener.Opened);
    }

    [Fact]
    public void opens_with_that_task_expanded_when_task_view_starts_afterwards()
    {
        _services.Add("Other");
        var task = _services.Add("Find me", "Details");

        _screen.Show(task.Id);
        StartTaskView();

        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void expands_that_task_at_once_when_task_view_is_already_open()
    {
        var other = _services.Add("Other", "Details");
        var task = _services.Add("Find me", "Details");
        StartTaskView();
        _model.Expand(other.Id);

        _screen.Show(task.Id);

        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void scrolls_the_task_into_view()
    {
        var task = _services.Add("Find me");
        StartTaskView();
        var scrolled = new List<ScrollRequest>();
        _model.ScrollRequested += (_, request) => scrolled.Add(request);

        _screen.Show(task.Id);

        Assert.Equal([new ScrollRequest(ScrollKind.Task, task.Id)], scrolled);
    }

    [Fact]
    public void clears_a_search_that_hides_the_task()
    {
        var task = _services.Add("Find me");
        _services.Add("Other");
        StartTaskView();
        _model.SetSearch("Other");

        _screen.Show(task.Id);

        Assert.Equal("", _model.SearchText);
        Assert.Contains(_model.OpenTasks, shown => shown.Id == task.Id);
        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void keeps_a_search_that_does_not_hide_the_task()
    {
        var task = _services.Add("Find me");
        _services.Add("Other");
        StartTaskView();
        _model.SetSearch("Find");

        _screen.Show(task.Id);

        Assert.Equal("Find", _model.SearchText);
        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void expands_a_collapsed_group_that_holds_the_task()
    {
        var task = _services.Add("Find me", "", "home");
        var other = _services.Add("Other", "", "work");
        StartTaskView();
        _model.ToggleGroup("home");
        _model.ToggleGroup("work");

        _screen.Show(task.Id);

        Assert.False(_model.IsCollapsed("home"));
        Assert.True(_model.IsCollapsed("work"));
        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
        Assert.Contains(other, _model.Groups.Single(group => group.Tag == "work").Tasks);
    }

    [Fact]
    public void leaves_a_group_that_is_not_collapsed_as_it_is()
    {
        var task = _services.Add("Find me", "", "work");
        _services.Add("Other", "", "home");
        StartTaskView();

        _screen.Show(task.Id);

        Assert.False(_model.IsCollapsed("work"));
        Assert.False(_model.IsCollapsed("home"));
        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void shows_the_resolved_tasks_when_the_task_is_resolved()
    {
        var task = _services.Add("Find me");
        _services.Add("Other");
        _services.Tasks.Resolve(task.Id);
        StartTaskView();
        Assert.Empty(_model.ResolvedTasks);

        _screen.Show(task.Id);

        Assert.Contains(_model.ResolvedTasks, shown => shown.Id == task.Id);
        Assert.Equal(task.Id, _model.ExpandedTask!.Id);
    }

    [Fact]
    public void opens_the_list_with_the_missing_task_message_when_the_task_no_longer_exists()
    {
        var other = _services.Add("Other");
        StartTaskView();

        _screen.Show("no-such-task");

        Assert.Equal(TaskFailureText.TaskMissingMessage, _model.Message);
        Assert.Null(_model.ExpandedTask);
        Assert.Equal([other.Id], _model.OpenTasks.Select(shown => shown.Id));
        Assert.Equal([TaskViewActivity], _opener.Opened);
    }
}
