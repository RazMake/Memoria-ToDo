using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

[Unit]
public sealed class TaskViewModelTests
{
    [Fact]
    public void shows_open_tasks_in_rank_order_and_hides_resolved_tasks_until_requested()
    {
        var services = new TaskViewTestServices();
        var first = services.Add("First");
        var second = services.Add("Second");
        services.Tasks.Resolve(first.Id);
        using var model = services.Model();
        model.Start(action => action(), false);

        Assert.Equal([second.Id], model.OpenTasks.Select(task => task.Id));
        Assert.Empty(model.ResolvedTasks);
        Assert.Equal(1, model.ResolvedCount);
        model.ToggleResolved();
        Assert.Equal([first.Id], model.ResolvedTasks.Select(task => task.Id));
    }

    [Fact]
    public void creates_one_description_view_only_on_expansion_and_releases_it_when_stopped()
    {
        var services = new TaskViewTestServices();
        var first = services.Add("First", "**Formatted**");
        var second = services.Add("Second", "Other");
        using var model = services.Model();
        model.Start(action => action(), false);
        Assert.Empty(services.Views);

        model.Expand(first.Id);
        Assert.Contains("<strong>Formatted</strong>", Assert.Single(services.Views).Pages.Single());
        model.Expand(second.Id);
        Assert.Equal(second.Id, model.ExpandedTask!.Id);
        Assert.Single(services.Views);
        model.Expand(second.Id);
        Assert.Null(model.ExpandedTask);
        model.Stop();
        Assert.True(services.Views[0].Disposed);
    }

    [Fact]
    public void description_failure_preserves_plain_markdown_and_logs_the_failure()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("First", "**Keep this**");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Expand(task.Id);
        services.Views[0].Fail("Renderer ended");

        Assert.Equal("**Keep this**", model.PlainDescription);
        Assert.NotEmpty(model.Message);
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error);
        Assert.True(services.Views[0].Disposed);
    }

    [Fact]
    public void opens_only_web_links_in_the_browser_and_task_links_reveal_their_target()
    {
        var services = new TaskViewTestServices();
        var source = services.Add("Source", "", "work");
        var target = services.Add("Target", "", "home");
        services.Tasks.Resolve(target.Id);
        using var model = services.Model();
        model.Start(action => action(), false);
        model.SetSearch("Source");
        model.Expand(source.Id);

        model.OpenLink("file:///private/data");
        model.OpenLink("javascript:alert(1)");
        Assert.Empty(services.Browser.Opened);
        model.OpenLink("https://example.com/");
        Assert.Equal(["https://example.com/"], services.Browser.Opened);
        model.OpenLink(services.Tasks.LinkAddress(target.Id));
        Assert.Equal(target.Id, model.ExpandedTask!.Id);
        Assert.Contains(model.ResolvedTasks, task => task.Id == target.Id);
        Assert.Equal("", model.SearchText);
    }

    [Fact]
    public void a_chooser_failure_reports_the_error_without_changing_the_tasks_or_using_the_default_browser()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Keep", "**Description**");
        var failure = new InvalidOperationException("The app picker couldn't open");
        services.Browser.ChooserFailure = failure;
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Expand(task.Id);

        model.OpenLink("https://teams.microsoft.com/l/message/example");

        Assert.Equal(failure.Message, model.Message);
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
        Assert.Equal(task.Id, Assert.Single(model.OpenTasks).Id);
        Assert.Equal(task.Id, Assert.Single(services.Tasks.All).Id);
        Assert.Empty(services.Browser.Opened);
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error && entry.Exception == failure);
    }

    [Theory]
    [InlineData("https://teams.microsoft.com/l/message/19%3Aexample%40thread.v2/123?context=%7B%22contextType%22%3A%22chat%22%7D#message")]
    [InlineData("https://TEAMS.MICROSOFT.COM:443/l/meetup-join/example")]
    [InlineData("https://teams.microsoft.com")]
    public void a_teams_link_asks_which_app_opens_it_and_keeps_the_full_address(string address)
    {
        var services = new TaskViewTestServices();
        using var model = services.Model();
        model.Start(action => action(), false);
        var informationBefore = services.Log.Events.Count(entry => entry.Level == LogEventLevel.Information);

        model.OpenLink(address);

        Assert.Equal([address], services.Browser.OpenedWithChooser);
        Assert.Empty(services.Browser.Opened);
        Assert.Equal(informationBefore + 1, services.Log.Events.Count(entry => entry.Level == LogEventLevel.Information));
    }

    [Theory]
    [InlineData("https://example.com/")]
    [InlineData("http://teams.microsoft.com/l/message/example")]
    [InlineData("https://teams.microsoft.com:8443/l/message/example")]
    [InlineData("https://eu.teams.microsoft.com/l/message/example")]
    [InlineData("https://teams.microsoft.com.example.com/l/message/example")]
    [InlineData("https://evilteams.microsoft.com/l/message/example")]
    [InlineData("https://teams.microsoft.com@example.com/l/message/example")]
    [InlineData("https://teams.cloud.microsoft/l/message/example")]
    [InlineData("https://teams.live.com/l/message/example")]
    [InlineData("https://example.com/?next=https://teams.microsoft.com/l/message/example")]
    public void other_web_links_keep_the_default_browser_without_a_chooser(string address)
    {
        var services = new TaskViewTestServices();
        using var model = services.Model();
        model.Start(action => action(), false);

        model.OpenLink(address);

        Assert.Equal([address], services.Browser.Opened);
        Assert.Empty(services.Browser.OpenedWithChooser);
    }

    [Fact]
    public void links_to_collapsed_resolved_tasks_preserve_a_search_that_matches_them()
    {
        var services = new TaskViewTestServices();
        var target = services.Add("Matching target", "", "work");
        services.Tasks.Resolve(target.Id);
        using var model = services.Model();
        model.Start(action => action(), false);
        model.SetSearch("Matching");

        model.OpenLink(services.Tasks.LinkAddress(target.Id));

        Assert.Equal("Matching", model.SearchText);
        Assert.Equal(target.Id, model.ExpandedTask!.Id);
        Assert.Contains(model.ResolvedTasks, task => task.Id == target.Id);
    }

    [Fact]
    public void a_link_to_a_task_awaiting_deletion_undoes_its_deletion_and_opens_it()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Keep", "**Description**");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Delete(task.Id);

        model.OpenLink(services.Tasks.LinkAddress(task.Id));

        Assert.Equal(task.Id, model.ExpandedTask?.Id);
        Assert.False(model.UndoPending);
        services.Time.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(task.Id, Assert.Single(services.Tasks.All).Id);
        Assert.Equal(task.Id, Assert.Single(model.OpenTasks).Id);
    }

    [Fact]
    public void missing_task_links_and_browser_failures_report_errors_without_changing_the_list()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Keep");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Expand(task.Id);
        model.OpenLink(services.Tasks.LinkAddress(services.Tasks.StartDraft().TaskId));
        Assert.Equal("This task no longer exists.", model.Message);
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
        services.Browser.Failure = new InvalidOperationException("No browser");
        model.OpenLink("https://example.com/");
        Assert.Contains("No browser", model.Message);
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void the_resolve_swipe_resolves_open_tasks_and_reopens_resolved_tasks(bool swapped, bool left)
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Swipe");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.ResolveSwipesLeft = swapped;
        model.Swipe(task.Id, left);
        Assert.NotNull(services.Tasks.All.Single().Resolved);
        model.Swipe(task.Id, left);
        Assert.Null(services.Tasks.All.Single().Resolved);
        Assert.False(model.UndoPending);
    }

    [Fact]
    public void deletion_hides_immediately_but_undo_preserves_the_file_until_the_deadline()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Keep");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Delete(task.Id);
        Assert.Empty(model.OpenTasks);
        Assert.Single(services.Tasks.All);
        Assert.True(model.UndoPending);
        model.Undo();
        services.Time.Advance(TimeSpan.FromSeconds(11));
        Assert.Equal(task.Id, Assert.Single(model.OpenTasks).Id);
        Assert.Single(services.Tasks.All);
        Assert.False(model.UndoPending);
    }

    [Fact]
    public void the_deadline_a_replacement_and_stopping_commit_pending_deletions()
    {
        var services = new TaskViewTestServices();
        var first = services.Add("First");
        var second = services.Add("Second");
        var third = services.Add("Third");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Delete(first.Id);
        services.Time.Advance(TimeSpan.FromSeconds(10));
        Assert.DoesNotContain(services.Tasks.All, task => task.Id == first.Id);
        model.Delete(second.Id);
        model.Delete(third.Id);
        Assert.DoesNotContain(services.Tasks.All, task => task.Id == second.Id);
        model.Stop();
        Assert.Empty(services.Tasks.All);
    }

    [Fact]
    public void failed_deletions_reappear_with_the_error_when_the_screen_returns()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Keep");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Delete(task.Id);
        services.Files.FailDeletesUnder(services.TaskFolder);
        model.Stop();
        model.Start(action => action(), false);
        Assert.Equal(task.Id, Assert.Single(model.OpenTasks).Id);
        Assert.Contains("Deleting is not allowed", model.Message);
        Assert.Contains(services.Log.Events, entry => entry.Level == LogEventLevel.Error);
    }

    [Fact]
    public void saved_changes_with_failed_notices_still_update_the_visible_list()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Resolve");
        using var model = services.Model();
        model.Start(action => action(), false);
        services.NoticesFail = true;
        model.Swipe(task.Id, false);
        Assert.Empty(model.OpenTasks);
        Assert.Equal(1, model.ResolvedCount);
        Assert.Contains("Saved", model.Message);
    }

    [Fact]
    public void undo_shows_a_deleted_task_again_in_its_place()
    {
        var services = new TaskViewTestServices();
        var third = services.Add("Third", "", "work");
        var second = services.Add("Second", "", "work");
        var first = services.Add("First", "", "work");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Delete(second.Id);
        Assert.Equal([first.Id, third.Id], model.Groups.Single().Tasks.Select(task => task.Id));

        model.Undo();

        Assert.Equal([first.Id, second.Id, third.Id], model.Groups.Single().Tasks.Select(task => task.Id));
        Assert.Equal(second.Title, model.Groups.Single().Tasks[1].Title);
    }

    [Fact]
    public void edit_opens_the_expanded_task_and_discarded_edits_can_be_reopened_by_undo()
    {
        var services = new TaskViewTestServices();
        var task = services.Add("Original");
        using var model = services.Model();
        model.Start(action => action(), false);
        model.Expand(task.Id);
        model.EditExpanded();
        Assert.Equal(task, Assert.Single(services.Edit.Opened).Started);
        var discarded = new DiscardedEdit(task, new TaskDraft(task.Id, "Unsaved", "Keep", ["work"]));
        model.Stop();
        services.Edit.Leave(discarded);
        model.Start(action => action(), false);
        Assert.True(model.UndoPending);
        model.Undo();
        Assert.Equal(discarded, services.Edit.Opened.Last());
        Assert.Equal("Original", services.Tasks.All.Single().Title);
    }

    [Fact]
    public void changes_from_other_screens_refresh_the_list_only_while_it_is_started()
    {
        var services = new TaskViewTestServices();
        using var model = services.Model();
        model.Start(action => action(), false);
        services.Add("Added");
        Assert.Single(model.OpenTasks);
        model.Stop();
        services.Add("While stopped");
        model.Start(action => action(), false);
        Assert.Equal(2, model.OpenTasks.Count);
    }
}
