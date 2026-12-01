using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>
/// The rows the groups show once some are collapsed: a collapsed group shows none and says how many it hides, and Up and Down
/// skip its rows. Groups come as the left side builds them, with a "No tag" group last.
/// </summary>
[Unit]
public class GroupPlanTests
{
    private readonly ListTasks _tasks = new();
    private readonly GroupCollapse _collapse = new();

    private IReadOnlyList<PlannedGroup> Plan()
    {
        var open = _tasks.Tasks.All.Where(task => task.Resolved is null).OrderBy(task => task.Rank, StringComparer.Ordinal).ToList();
        return GroupPlan.Of(TagGroups.Of(open, new Memoria.ToDo.Shared.Fakes.FakeTagOrder()), _collapse);
    }

    private static IReadOnlyList<string> Titles(PlannedGroup group) => [.. group.Rows.Select(task => task.Title)];

    private TaskItem Task(string title) => _tasks.Tasks.All.Single(task => task.Title == title);

    private RowPosition At(string? tag, string title) => new(tag, Task(title).Id);

    private string? NeighborTitle(RowPosition from, int step) =>
        GroupPlan.Neighbor(Plan(), from, step) is { } next ? _tasks.Tasks.All.Single(task => task.Id == next.TaskId).Title : null;

    // ---- What each group shows ----

    [Fact]
    public void An_expanded_group_shows_all_its_rows_in_order_and_no_count()
    {
        _tasks.Add("B", "", "home");
        _tasks.Add("A", "", "home");

        var group = Plan().Single();

        Assert.Equal("home", group.Tag);
        Assert.False(group.Collapsed);
        Assert.Equal(["A", "B"], Titles(group));
        Assert.Equal(2, group.TaskCount);
        Assert.Equal("", group.CountText);
    }

    [Fact]
    public void A_collapsed_group_shows_no_rows_and_a_count_of_the_tasks_it_hides()
    {
        _tasks.Add("C", "", "home");
        _tasks.Add("B", "", "home");
        _tasks.Add("A", "", "home");
        _collapse.Toggle("home");

        var group = Plan().Single();

        Assert.True(group.Collapsed);
        Assert.Empty(group.Rows);
        Assert.Equal(3, group.TaskCount);
        Assert.Equal("( 3 )", group.CountText);
    }

    [Fact]
    public void The_No_tag_group_collapses_too()
    {
        _tasks.Add("Plain");
        _tasks.Add("Tagged", "", "home");
        _collapse.Toggle(null);

        var plan = Plan();

        Assert.Equal(["home", null], plan.Select(group => group.Tag));
        Assert.False(plan[0].Collapsed);
        Assert.True(plan[1].Collapsed);
        Assert.Equal("( 1 )", plan[1].CountText);
    }

    [Fact]
    public void A_collapsed_group_stays_where_it_is_among_the_groups()
    {
        _tasks.Add("One", "", "charlie");
        _tasks.Add("Two", "", "beta");
        _tasks.Add("Three", "", "alpha");
        _collapse.Toggle("beta");

        Assert.Equal(["alpha", "beta", "charlie"], Plan().Select(group => group.Tag));
    }

    [Fact]
    public void A_task_with_several_tags_is_hidden_by_collapsing_its_first_tags_group_only()
    {
        _tasks.Add("Buy milk", "", "home", "errand");
        _tasks.Add("Errands", "", "errand");
        _collapse.Toggle("home");

        var plan = Plan();

        Assert.Equal(["errand", "home"], plan.Select(group => group.Tag));
        Assert.Equal(["Errands"], Titles(plan[0]));
        Assert.Empty(plan[1].Rows);
        Assert.Equal(1, plan[1].TaskCount);
    }

    [Fact]
    public void Collapsing_a_tag_that_is_second_on_a_task_leaves_the_task_showing_in_its_first_tags_group()
    {
        _tasks.Add("Buy milk", "", "home", "errand");
        _tasks.Add("Errands", "", "errand");
        _collapse.Toggle("errand");

        var plan = Plan();

        Assert.Equal(["Buy milk"], Titles(plan.Single(group => group.Tag == "home")));
        Assert.Empty(plan.Single(group => group.Tag == "errand").Rows);
    }

    // ---- Up and Down ----

    [Theory]
    [InlineData("home", "HOME")]
    [InlineData("Home", "HOME")]
    [InlineData("HOME", "home")]
    public void Up_and_Down_find_rows_regardless_of_the_groups_letter_case(string tag, string lookupTag)
    {
        _tasks.Add("Second");
        _tasks.Add("First");
        IReadOnlyList<PlannedGroup> plan = [new(tag, 2, false, [Task("First"), Task("Second")])];

        Assert.Equal(At(tag, "Second"), GroupPlan.Neighbor(plan, At(lookupTag, "First"), 1));
        Assert.Equal(At(tag, "First"), GroupPlan.Neighbor(plan, At(lookupTag, "Second"), -1));
    }

    [Fact]
    public void Down_goes_to_the_next_row_in_the_group_and_then_to_the_first_row_of_the_next_group()
    {
        _tasks.Add("B2", "", "work");
        _tasks.Add("B1", "", "work");
        _tasks.Add("A2", "", "home");
        _tasks.Add("A1", "", "home");

        Assert.Equal("A2", NeighborTitle(At("home", "A1"), 1));
        Assert.Equal("B1", NeighborTitle(At("home", "A2"), 1));
        Assert.Equal("B2", NeighborTitle(At("work", "B1"), 1));
    }

    [Fact]
    public void Up_goes_back_across_groups()
    {
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");

        Assert.Equal("A1", NeighborTitle(At("work", "B1"), -1));
    }

    [Fact]
    public void There_is_no_row_above_the_first_or_below_the_last()
    {
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");

        Assert.Null(NeighborTitle(At("home", "A1"), -1));
        Assert.Null(NeighborTitle(At("work", "B1"), 1));
    }

    [Fact]
    public void Down_skips_the_rows_of_a_collapsed_group()
    {
        _tasks.Add("C1", "", "zoo");
        _tasks.Add("B2", "", "work");
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");
        _collapse.Toggle("work");

        Assert.Equal("C1", NeighborTitle(At("home", "A1"), 1));
    }

    [Fact]
    public void Up_skips_the_rows_of_a_collapsed_group()
    {
        _tasks.Add("C1", "", "zoo");
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");
        _collapse.Toggle("work");

        Assert.Equal("A1", NeighborTitle(At("zoo", "C1"), -1));
    }

    [Fact]
    public void There_is_no_row_below_when_every_later_group_is_collapsed()
    {
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");
        _collapse.Toggle("work");

        Assert.Null(NeighborTitle(At("home", "A1"), 1));
    }

    [Fact]
    public void Down_goes_from_the_last_tagged_group_to_the_No_tag_group()
    {
        _tasks.Add("Plain");
        _tasks.Add("Tagged", "", "home");

        Assert.Equal("Plain", NeighborTitle(At("home", "Tagged"), 1));
    }

    [Fact]
    public void A_task_with_several_tags_has_a_place_only_in_its_first_tags_group_where_Down_goes()
    {
        _tasks.Add("Z", "", "work");
        _tasks.Add("Buy milk", "", "home", "errand");
        _tasks.Add("Next", "", "errand");

        // errand shows "Next" only; home shows "Buy milk" only.
        Assert.Equal("Buy milk", NeighborTitle(At("errand", "Next"), 1));
        Assert.Equal("Z", NeighborTitle(At("home", "Buy milk"), 1));
        Assert.Null(NeighborTitle(At("errand", "Buy milk"), 1));
    }

    [Fact]
    public void A_row_that_does_not_show_has_no_neighbor()
    {
        _tasks.Add("B1", "", "work");
        _tasks.Add("A1", "", "home");
        _tasks.Add("A2", "", "home");
        _collapse.Toggle("home");

        Assert.Null(NeighborTitle(At("home", "A1"), 1));
        Assert.Null(NeighborTitle(At("home", "A1"), -1));
    }
}
