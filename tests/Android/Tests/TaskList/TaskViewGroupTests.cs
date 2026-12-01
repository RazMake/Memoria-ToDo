using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>Open tasks under tag group headings, as Task View's model hands them to the views. The grouping rule itself is Tasks' tests.</summary>
[Unit]
public sealed class TaskViewModel_grouping_tasks
{
    private readonly TaskViewTestServices _services = new();

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    private string[] RankOrder(params TaskItem[] tasks) =>
        [.. _services.Tasks.All.Where(all => tasks.Any(task => task.Id == all.Id)).Select(task => task.Id)];

    [Fact]
    public void shows_the_groups_in_the_tag_order_with_no_tag_last()
    {
        _services.Add("Untagged");
        _services.Add("Home task", "", "home");
        _services.Add("Work task", "", "work");
        _services.TagOrder.Seed("work", "home");
        using var model = StartedModel();

        Assert.Equal(["work", "home", null], model.Groups.Select(group => group.Tag));
    }

    [Fact]
    public void shows_a_task_under_its_first_tag_only()
    {
        var task = _services.Add("Two tags", "", "home", "work");
        _services.TagOrder.Seed("work", "home");
        using var model = StartedModel();

        var group = Assert.Single(model.Groups);
        Assert.Equal("home", group.Tag);
        Assert.Equal([task.Id], group.Tasks.Select(shown => shown.Id));
    }

    [Fact]
    public void keeps_the_rank_order_within_a_group()
    {
        var a = _services.Add("A", "", "work");
        var b = _services.Add("B", "", "work");
        var c = _services.Add("C", "", "work");
        using var model = StartedModel();

        Assert.Equal(RankOrder(a, b, c), model.Groups.Single().Tasks.Select(task => task.Id));
    }

    [Fact]
    public void leaves_resolved_tasks_and_a_task_awaiting_deletion_out_of_the_groups_and_hides_a_group_left_empty()
    {
        var kept = _services.Add("Kept", "", "work");
        var resolved = _services.Add("Resolved", "", "home");
        var deleted = _services.Add("Deleted", "", "play");
        _services.Tasks.Resolve(resolved.Id);
        using var model = StartedModel();

        model.Delete(deleted.Id);

        var group = Assert.Single(model.Groups);
        Assert.Equal("work", group.Tag);
        Assert.Equal([kept.Id], group.Tasks.Select(task => task.Id));
        Assert.Equal(1, model.ResolvedCount);
    }

    [Fact]
    public void moves_a_task_to_another_group_after_its_first_tag_changes()
    {
        var task = _services.Add("Moves", "", "work");
        _services.Add("Stays", "", "home");
        using var model = StartedModel();

        _services.Tasks.SaveEdit(task, new TaskDraft(task.Id, task.Title, task.Description, ["home"]));

        Assert.Equal(["home"], model.Groups.Select(group => group.Tag));
        Assert.Equal(2, model.Groups.Single().Tasks.Count);
    }
}

/// <summary>A tap on a heading collapses its group; collapsed groups live as long as the model, and nothing stores them.</summary>
[Unit]
public sealed class TaskViewModel_collapsing_groups
{
    private readonly TaskViewTestServices _services = new();

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    [Fact]
    public void starts_with_every_group_expanded()
    {
        _services.Add("Tagged", "", "work");
        _services.Add("Untagged");
        using var model = StartedModel();

        Assert.False(model.IsCollapsed("work"));
        Assert.False(model.IsCollapsed(null));
    }

    [Fact]
    public void collapses_a_group_and_expands_it_again()
    {
        _services.Add("Tagged", "", "work");
        using var model = StartedModel();

        model.ToggleGroup("work");
        Assert.True(model.IsCollapsed("work"));
        model.ToggleGroup("work");
        Assert.False(model.IsCollapsed("work"));
    }

    [Fact]
    public void collapses_the_no_tag_group_the_same_way()
    {
        _services.Add("Untagged");
        _services.Add("Tagged", "", "work");
        using var model = StartedModel();

        model.ToggleGroup(null);

        Assert.True(model.IsCollapsed(null));
        Assert.False(model.IsCollapsed("work"));
    }

    [Fact]
    public void a_collapsed_group_still_lists_its_tasks_so_its_heading_can_count_them()
    {
        _services.Add("One", "", "work");
        _services.Add("Two", "", "work");
        using var model = StartedModel();

        model.ToggleGroup("work");

        var group = Assert.Single(model.Groups);
        Assert.Equal(2, group.Tasks.Count);
    }

    [Fact]
    public void a_collapsed_group_counts_only_the_tasks_a_search_matches()
    {
        _services.Add("Find one", "", "work");
        _services.Add("Find two", "", "work");
        _services.Add("Other", "", "work");
        using var model = StartedModel();
        model.ToggleGroup("work");

        model.SetSearch("find");

        Assert.Equal(2, Assert.Single(model.Groups).Tasks.Count);
    }

    [Fact]
    public void a_link_to_a_task_expands_the_collapsed_group_that_holds_it()
    {
        var task = _services.Add("Target", "", "work");
        _services.Add("Other", "", "home");
        using var model = StartedModel();
        model.ToggleGroup("work");
        model.ToggleGroup("home");

        model.OpenLink(_services.Tasks.LinkAddress(task.Id));

        Assert.False(model.IsCollapsed("work"));
        Assert.True(model.IsCollapsed("home"));
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
    }

    [Fact]
    public void revealing_a_task_expands_the_collapsed_group_that_holds_it()
    {
        var task = _services.Add("Target", "", "work");
        using var model = StartedModel();
        model.ToggleGroup("work");

        model.Reveal(task.Id);

        Assert.False(model.IsCollapsed("work"));
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
    }

    [Fact]
    public void revealing_a_task_before_the_view_starts_expands_its_group_when_it_starts()
    {
        var task = _services.Add("Target", "", "work");
        using var model = StartedModel();
        model.ToggleGroup("work");
        model.Stop();

        model.Reveal(task.Id);
        model.Start(action => action(), false);

        Assert.False(model.IsCollapsed("work"));
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
    }

    [Fact]
    public void collapsing_the_group_of_the_expanded_task_keeps_that_task_expanded_for_when_the_group_reopens()
    {
        var task = _services.Add("Open one", "Details", "work");
        using var model = StartedModel();
        model.Expand(task.Id);

        model.ToggleGroup("work");
        Assert.Equal(task.Id, model.ExpandedTask?.Id);
        model.ToggleGroup("work");

        Assert.Equal(task.Id, model.ExpandedTask?.Id);
    }

    [Fact]
    public void keeps_groups_collapsed_across_edit_stopping_and_starting_again()
    {
        var task = _services.Add("Edit me", "Details", "work");
        _services.Add("Other", "", "home");
        using var model = StartedModel();
        model.Expand(task.Id);
        model.ToggleGroup("home");

        model.EditExpanded();
        model.Stop();
        model.Start(action => action(), false);

        Assert.True(model.IsCollapsed("home"));
        Assert.False(model.IsCollapsed("work"));
    }

    [Fact]
    public void keeps_groups_collapsed_while_the_activity_is_recreated()
    {
        _services.Add("Tagged", "", "work");
        using var model = StartedModel();
        model.ToggleGroup("work");

        model.Stop();
        model.Start(action => action(), true);

        Assert.True(model.IsCollapsed("work"));
    }

    [Fact]
    public void a_new_model_starts_with_every_group_expanded_because_nothing_stores_the_collapsed_ones()
    {
        _services.Add("Tagged", "", "work");
        using (var first = StartedModel())
        {
            first.ToggleGroup("work");
        }

        using var second = StartedModel();

        Assert.False(second.IsCollapsed("work"));
    }
}

/// <summary>Search keeps the groups, and the tag chips that filtered the list are gone.</summary>
[Unit]
public sealed class TaskViewModel_searching_within_groups
{
    private readonly TaskViewTestServices _services = new();

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    [Fact]
    public void shows_only_the_matching_tasks_in_each_group_and_hides_a_group_with_no_match()
    {
        var workMatch = _services.Add("Find work", "", "work");
        _services.Add("Other work", "", "work");
        _services.Add("Other home", "", "home");
        _services.Add("Find untagged");
        using var model = StartedModel();

        model.SetSearch("find");

        Assert.Equal(["work", null], model.Groups.Select(group => group.Tag));
        Assert.Equal([workMatch.Id], model.Groups[0].Tasks.Select(task => task.Id));
        Assert.Equal("Find untagged", Assert.Single(model.Groups[1].Tasks).Title);
    }

    [Fact]
    public void finds_a_task_by_a_tag_that_is_not_its_first_and_shows_it_under_its_first_tag()
    {
        var task = _services.Add("Plain title", "", "home", "work");
        _services.Add("Other", "", "play");
        using var model = StartedModel();

        model.SetSearch("work");

        var group = Assert.Single(model.Groups);
        Assert.Equal("home", group.Tag);
        Assert.Equal([task.Id], group.Tasks.Select(shown => shown.Id));
    }

    [Fact]
    public void keeps_each_collapsed_group_as_the_user_left_it_while_searching()
    {
        _services.Add("Find work", "", "work");
        _services.Add("Find home", "", "home");
        using var model = StartedModel();
        model.ToggleGroup("work");

        model.SetSearch("find");

        Assert.True(model.IsCollapsed("work"));
        Assert.False(model.IsCollapsed("home"));
        model.SetSearch("");
        Assert.True(model.IsCollapsed("work"));
    }

    [Fact]
    public void counts_only_the_matching_resolved_tasks()
    {
        var matching = _services.Add("Find resolved");
        var other = _services.Add("Other resolved");
        _services.Tasks.Resolve(matching.Id);
        _services.Tasks.Resolve(other.Id);
        using var model = StartedModel();
        Assert.Equal(2, model.ResolvedCount);

        model.SetSearch("find");

        Assert.Equal(1, model.ResolvedCount);
    }

    [Fact]
    public void a_search_that_matches_nothing_leaves_no_groups()
    {
        _services.Add("Task", "", "work");
        using var model = StartedModel();

        model.SetSearch("zzz");

        Assert.Empty(model.Groups);
    }
}

/// <summary>A drag moves a task among its group's shown tasks, or among the resolved tasks, never beyond them.</summary>
[Unit]
public sealed class TaskViewModel_dragging_tasks
{
    private readonly TaskViewTestServices _services = new();

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.Start(action => action(), false);
        return model;
    }

    private static string[] Ids(IEnumerable<TaskItem> tasks) => [.. tasks.Select(task => task.Id)];

    [Fact]
    public void moves_a_task_before_another_in_its_group()
    {
        var last = _services.Add("Last", "", "work");
        var middle = _services.Add("Middle", "", "work");
        var first = _services.Add("First", "", "work");
        using var model = StartedModel();

        model.Move(last.Id, middle.Id, true);

        Assert.Equal([first.Id, last.Id, middle.Id], Ids(model.Groups.Single().Tasks));
    }

    [Fact]
    public void moves_a_task_after_another_in_its_group()
    {
        var last = _services.Add("Last", "", "work");
        var middle = _services.Add("Middle", "", "work");
        var first = _services.Add("First", "", "work");
        using var model = StartedModel();

        model.Move(first.Id, middle.Id, false);

        Assert.Equal([middle.Id, first.Id, last.Id], Ids(model.Groups.Single().Tasks));
    }

    [Fact]
    public void takes_the_neighbors_from_the_groups_shown_tasks_while_a_search_hides_others()
    {
        var last = _services.Add("Find last", "", "work");
        var hidden = _services.Add("Hidden", "", "work");
        var middle = _services.Add("Find middle", "", "work");
        var first = _services.Add("Find first", "", "work");
        using var model = StartedModel();
        model.SetSearch("find");

        model.Move(last.Id, middle.Id, true);

        model.SetSearch("");
        Assert.Equal([first.Id, last.Id, middle.Id], Ids(model.Groups.Single().Tasks.Where(task => task.Id != hidden.Id)));
    }

    [Fact]
    public void refuses_to_move_a_task_into_another_group()
    {
        var work = _services.Add("Work", "", "work");
        var home = _services.Add("Home", "", "home");
        using var model = StartedModel();
        var before = Ids(_services.Tasks.All);

        Assert.Throws<ArgumentException>(() => model.Move(work.Id, home.Id, true));

        Assert.Equal(before, Ids(_services.Tasks.All));
    }

    [Fact]
    public void refuses_to_move_a_task_between_the_open_and_resolved_lists()
    {
        var open = _services.Add("Open", "", "work");
        var resolved = _services.Add("Resolved", "", "work");
        _services.Tasks.Resolve(resolved.Id);
        using var model = StartedModel();
        model.ToggleResolved();
        var before = Ids(_services.Tasks.All);

        Assert.Throws<ArgumentException>(() => model.Move(open.Id, resolved.Id, true));

        Assert.Equal(before, Ids(_services.Tasks.All));
    }

    [Fact]
    public void moves_a_resolved_task_among_the_resolved_tasks()
    {
        var a = _services.Add("A");
        var b = _services.Add("B");
        _services.Tasks.Resolve(a.Id);
        _services.Tasks.Resolve(b.Id);
        using var model = StartedModel();
        model.ToggleResolved();
        var shown = Ids(model.ResolvedTasks);

        model.Move(shown[1], shown[0], true);

        Assert.Equal([shown[1], shown[0]], Ids(model.ResolvedTasks));
    }
}
