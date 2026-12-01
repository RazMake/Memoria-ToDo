using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>
/// When the model asks the list to scroll: to newly shown content only, and again when a description's height arrives late.
/// A request names what to bring into view: a task by its ID, a group by its tag (null for "No tag"), or the resolved list.
/// </summary>
[Unit]
public sealed class TaskViewModel_requesting_scrolls
{
    private readonly TaskViewTestServices _services = new();
    private readonly List<ScrollRequest> _requests = [];

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        model.ScrollRequested += (_, request) => _requests.Add(request);
        return model;
    }

    [Fact]
    public void expanding_a_task_requests_a_scroll_to_it()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();

        model.Expand(task.Id);

        Assert.Equal([new ScrollRequest(ScrollKind.Task, task.Id)], _requests);
    }

    [Fact]
    public void collapsing_a_task_requests_no_scroll()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Expand(task.Id);
        _requests.Clear();

        model.Expand(task.Id);

        Assert.Empty(_requests);
    }

    [Fact]
    public void opening_the_resolved_list_requests_a_scroll_to_it_and_closing_it_requests_none()
    {
        var task = _services.Add("Done");
        _services.Tasks.Resolve(task.Id);
        using var model = StartedModel();

        model.ToggleResolved();
        Assert.Equal([new ScrollRequest(ScrollKind.ResolvedList, null)], _requests);
        _requests.Clear();
        model.ToggleResolved();

        Assert.Empty(_requests);
    }

    [Fact]
    public void expanding_a_group_requests_a_scroll_to_it_and_collapsing_it_requests_none()
    {
        _services.Add("Task", "", "work");
        using var model = StartedModel();

        model.ToggleGroup("work");
        Assert.Empty(_requests);
        model.ToggleGroup("work");

        Assert.Equal([new ScrollRequest(ScrollKind.Group, "work")], _requests);
    }

    [Fact]
    public void expanding_the_no_tag_group_names_no_tag()
    {
        _services.Add("Task");
        using var model = StartedModel();
        model.ToggleGroup(null);

        model.ToggleGroup(null);

        Assert.Equal([new ScrollRequest(ScrollKind.Group, null)], _requests);
    }

    [Fact]
    public void a_task_link_requests_a_scroll_to_its_task()
    {
        var target = _services.Add("Target", "", "home");
        _services.Add("Source", "", "work");
        using var model = StartedModel();

        model.OpenLink(_services.Tasks.LinkAddress(target.Id));

        Assert.Contains(new ScrollRequest(ScrollKind.Task, target.Id), _requests);
    }

    [Fact]
    public void undoing_a_delete_requests_a_scroll_to_the_restored_task()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Delete(task.Id);
        _requests.Clear();

        model.Undo();

        Assert.Contains(new ScrollRequest(ScrollKind.Task, task.Id), _requests);
    }

    [Fact]
    public void undoing_a_delete_leaves_the_restored_task_collapsed()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Delete(task.Id);

        model.Undo();

        Assert.Null(model.ExpandedTask);
    }

    [Fact]
    public void undoing_a_delete_expands_the_collapsed_group_of_the_restored_task()
    {
        var task = _services.Add("Task", "", "work");
        _services.Add("Other", "", "home");
        using var model = StartedModel();
        model.ToggleGroup("work");
        model.Delete(task.Id);

        model.Undo();

        Assert.False(model.IsCollapsed("work"));
        Assert.Contains(model.Groups.Single(group => group.Tag == "work").Tasks, shown => shown.Id == task.Id);
        Assert.Null(model.ExpandedTask);
    }

    [Fact]
    public void undoing_a_delete_opens_the_resolved_tasks_for_a_restored_resolved_task()
    {
        var task = _services.Add("Done");
        _services.Add("Other");
        _services.Tasks.Resolve(task.Id);
        using var model = StartedModel();
        model.Delete(task.Id);
        _requests.Clear();

        model.Undo();

        Assert.Contains(model.ResolvedTasks, shown => shown.Id == task.Id);
        Assert.Contains(new ScrollRequest(ScrollKind.Task, task.Id), _requests);
        Assert.Null(model.ExpandedTask);
    }

    [Fact]
    public void undoing_a_delete_clears_a_search_that_hides_the_restored_task()
    {
        var task = _services.Add("Find me");
        _services.Add("Other");
        using var model = StartedModel();
        model.Delete(task.Id);
        model.SetSearch("Other");

        model.Undo();

        Assert.Equal("", model.SearchText);
        Assert.Contains(model.OpenTasks, shown => shown.Id == task.Id);
        Assert.Null(model.ExpandedTask);
    }

    [Fact]
    public void a_late_description_height_requests_the_scroll_again()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Expand(task.Id);
        _requests.Clear();

        model.DescriptionHeightChanged();

        Assert.Equal([new ScrollRequest(ScrollKind.Task, task.Id)], _requests);
    }

    [Fact]
    public void a_late_description_height_requests_no_scroll_once_the_user_touched_the_list()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Expand(task.Id);
        _requests.Clear();

        model.ListTouched();
        model.DescriptionHeightChanged();

        Assert.Empty(_requests);
    }

    [Fact]
    public void the_next_tap_on_a_task_makes_a_late_height_request_a_scroll_again_after_a_touch()
    {
        var first = _services.Add("First", "Details", "work");
        var second = _services.Add("Second", "Details", "work");
        using var model = StartedModel();
        model.Expand(first.Id);
        model.ListTouched();

        model.Expand(second.Id);
        _requests.Clear();
        model.DescriptionHeightChanged();

        Assert.Equal([new ScrollRequest(ScrollKind.Task, second.Id)], _requests);
    }

    [Fact]
    public void a_task_link_makes_a_late_height_request_a_scroll_again_after_a_touch()
    {
        var target = _services.Add("Target", "Details", "home");
        using var model = StartedModel();
        model.ListTouched();

        model.OpenLink(_services.Tasks.LinkAddress(target.Id));
        _requests.Clear();
        model.DescriptionHeightChanged();

        Assert.Equal([new ScrollRequest(ScrollKind.Task, target.Id)], _requests);
    }

    [Fact]
    public void a_late_height_requests_no_scroll_when_no_task_is_expanded()
    {
        _services.Add("Task", "Details", "work");
        using var model = StartedModel();

        model.DescriptionHeightChanged();

        Assert.Empty(_requests);
    }

    [Fact]
    public void a_late_height_requests_no_scroll_after_the_task_collapsed()
    {
        var task = _services.Add("Task", "Details", "work");
        using var model = StartedModel();
        model.Expand(task.Id);
        model.Expand(task.Id);
        _requests.Clear();

        model.DescriptionHeightChanged();

        Assert.Empty(_requests);
    }
}
