using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Tasks.Tests;

/// <summary>The tag groups both apps' Task Views show: one for each first tag, in the tag order's order, then a last "No tag" group.</summary>
[Unit]
public sealed class TagGroupsTests
{
    private readonly FakeTagOrder _order = new();

    private static TaskItem Task(string title, params string[] tags) =>
        new("id-" + title, title, "", "a0", tags, TasksFixture.Start, TasksFixture.Start, null);

    private IReadOnlyList<TaskGroup> Groups(params TaskItem[] tasks) => TagGroups.Of(tasks, _order);

    private static IReadOnlyList<string?> Tags(IEnumerable<TaskGroup> groups) => [.. groups.Select(group => group.Tag)];

    private static IReadOnlyList<string> Titles(TaskGroup group) => [.. group.Tasks.Select(task => task.Title)];

    private static TaskGroup Group(IEnumerable<TaskGroup> groups, string? tag) => groups.Single(group => group.Tag == tag);

    [Fact]
    public void Names_the_group_of_tasks_with_no_tag_No_tag()
    {
        Assert.Equal("No tag", TagGroups.NoTagText);
    }

    [Fact]
    public void Makes_a_group_for_each_tag_in_alphabetical_order()
    {
        var groups = Groups(Task("One", "charlie"), Task("Two", "beta"), Task("Three", "alpha"));

        Assert.Equal(["alpha", "beta", "charlie"], Tags(groups));
    }

    [Fact]
    public void Makes_a_group_for_each_first_tag_that_differs_only_in_a_letter_with_two_lowercase_forms()
    {
        var groups = Groups(Task("One", "σ"), Task("Two", "ς"));

        Assert.Equal(["ς", "σ"], Tags(groups).Order(StringComparer.Ordinal));
        Assert.Equal(["One"], Titles(Group(groups, "σ")));
        Assert.Equal(["Two"], Titles(Group(groups, "ς")));
    }

    [Fact]
    public void Puts_the_tasks_without_a_tag_in_a_last_group_named_by_a_null_tag()
    {
        var groups = Groups(Task("Plain"), Task("Tagged", "zebra"));

        Assert.Equal(["zebra", null], Tags(groups));
        Assert.Equal(["Plain"], Titles(groups[^1]));
    }

    [Fact]
    public void Shows_a_task_with_several_tags_only_in_its_first_tags_group()
    {
        var groups = Groups(Task("Buy milk", "home", "errand"));

        Assert.Equal(["home"], Tags(groups));
        Assert.Equal(["Buy milk"], Titles(Group(groups, "home")));
    }

    [Fact]
    public void Makes_no_group_for_a_tag_that_is_never_the_first_tag_of_a_task()
    {
        var groups = Groups(Task("Buy milk", "home", "errand"), Task("Call Ana", "work", "errand", "home"));

        Assert.Equal(["home", "work"], Tags(groups));
    }

    [Fact]
    public void Gives_a_tag_a_group_once_a_task_has_it_first()
    {
        var groups = Groups(Task("Buy milk", "home", "errand"), Task("Errands", "errand"));

        Assert.Equal(["errand", "home"], Tags(groups));
        Assert.Equal(["Errands"], Titles(Group(groups, "errand")));
        Assert.Equal(["Buy milk"], Titles(Group(groups, "home")));
    }

    [Fact]
    public void Keeps_the_given_task_order_inside_each_group()
    {
        var groups = Groups(Task("A", "work"), Task("B", "home"), Task("C", "work"), Task("Both", "home", "work"));

        Assert.Equal(["A", "C"], Titles(Group(groups, "work")));
        Assert.Equal(["B", "Both"], Titles(Group(groups, "home")));
    }

    [Fact]
    public void Makes_no_group_when_there_are_no_tasks()
    {
        Assert.Empty(Groups());
    }

    [Fact]
    public void Makes_only_the_No_tag_group_when_no_task_has_a_tag()
    {
        var groups = Groups(Task("One"), Task("Two"));

        Assert.Equal([null], Tags(groups));
        Assert.Equal(["One", "Two"], Titles(groups[0]));
    }

    [Fact]
    public void Puts_the_groups_in_the_tag_orders_order()
    {
        _order.Seed("work", "home");

        Assert.Equal(["work", "home"], Tags(Groups(Task("One", "home"), Task("Two", "work"))));
    }

    [Fact]
    public void Puts_a_tag_with_no_place_on_top_of_the_placed_ones()
    {
        _order.Seed("work", "home");

        Assert.Equal(["alpha", "work", "home"], Tags(Groups(Task("One", "home"), Task("Two", "work"), Task("Three", "alpha"))));
    }

    [Fact]
    public void Keeps_the_No_tag_group_last_whatever_the_tag_order_says()
    {
        _order.Seed("work", "home");

        Assert.Equal(["work", "home", null], Tags(Groups(Task("Plain"), Task("One", "home"), Task("Two", "work"))));
    }

    [Fact]
    public void Leaves_out_a_placed_tag_that_no_task_has_first()
    {
        _order.Seed("work", "play", "home");

        Assert.Equal(["work", "home"], Tags(Groups(Task("One", "home"), Task("Two", "work"))));
    }

    [Fact]
    public void Rejects_null_tasks()
    {
        Assert.Throws<ArgumentNullException>(() => TagGroups.Of(null!, _order));
    }

    [Fact]
    public void Rejects_a_null_tag_order()
    {
        Assert.Throws<ArgumentNullException>(() => TagGroups.Of([], null!));
    }
}
