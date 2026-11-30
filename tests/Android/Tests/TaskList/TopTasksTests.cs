using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;
using IContacts = Memoria.ToDo.Shared.Contacts.IContacts;

namespace Memoria.ToDo.Android.TaskList.Tests;

[Unit]
public sealed class TopTasks_creating
{
    private readonly TaskViewTestServices _services = new();
    private readonly Serilog.ILogger _logger = new InMemoryLogSink().CreateLogger();

    [Fact]
    public void rejects_null_tasks()
    {
        Assert.Throws<ArgumentNullException>(() => TopTasks.Create(null!, _services.Contacts, _logger));
    }

    [Fact]
    public void rejects_null_contacts()
    {
        Assert.Throws<ArgumentNullException>(() => TopTasks.Create(_services.Tasks, (IContacts)null!, _logger));
    }

    [Fact]
    public void rejects_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => TopTasks.Create(_services.Tasks, _services.Contacts, null!));
    }
}

[Unit]
public sealed class TopTasks_listing_the_first_open_tasks
{
    private readonly TaskViewTestServices _services = new();

    private ITopTasks Top() => TopTasks.Create(_services.Tasks, _services.Contacts, _services.Log.CreateLogger());

    private string[] OpenInRankOrder() => [.. _services.Tasks.All.Where(task => task.Resolved is null).Select(task => task.Id)];

    [Fact]
    public void gives_the_open_tasks_in_rank_order()
    {
        _services.Add("One");
        _services.Add("Two");
        _services.Add("Three");

        var top = Top().First(10);

        Assert.Equal(3, top.Count);
        Assert.Equal(OpenInRankOrder(), top.Select(task => task.Id));
    }

    [Fact]
    public void gives_at_most_the_count_asked_for_from_the_front_of_the_order()
    {
        _services.Add("One");
        _services.Add("Two");
        _services.Add("Three");

        var top = Top().First(2);

        Assert.Equal(OpenInRankOrder().Take(2), top.Select(task => task.Id));
    }

    [Fact]
    public void gives_fewer_when_there_are_fewer_open_tasks()
    {
        var only = _services.Add("Only");

        Assert.Equal([only.Id], Top().First(5).Select(task => task.Id));
    }

    [Fact]
    public void gives_nothing_when_there_are_no_tasks()
    {
        Assert.Empty(Top().First(5));
    }

    [Fact]
    public void never_gives_resolved_tasks()
    {
        var resolved = _services.Add("Done");
        var open = _services.Add("Open");
        _services.Tasks.Resolve(resolved.Id);

        var top = Top().First(10);

        Assert.Equal([open.Id], top.Select(task => task.Id));
    }

    [Fact]
    public void gives_each_title_as_plain_text_with_its_mentions_current_text_and_no_markdown()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var task = _services.Add($"Call {TaskViewTestServices.OldAna} **now** and [site](https://example.com/)");

        var top = Assert.Single(Top().First(5));

        Assert.Equal(task.Id, top.Id);
        Assert.Equal("Call Ana Pop now and site", top.Title);
    }

    [Fact]
    public void gives_the_stored_text_of_a_mention_whose_contact_is_gone()
    {
        _services.UseContacts(TaskViewTestServices.Bob());
        _services.Add($"Call {TaskViewTestServices.OldAna}");

        Assert.Equal("Call Old Name", Assert.Single(Top().First(5)).Title);
    }

    [Fact]
    public void gives_the_current_text_again_after_the_contacts_change()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        _services.Add($"Call {TaskViewTestServices.OldAna}");
        var top = Top();

        _services.ChangeContacts(TaskViewTestServices.Ana("Ana Maria Pop"));

        Assert.Equal("Call Ana Maria Pop", Assert.Single(top.First(5)).Title);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void rejects_a_count_that_is_not_positive(int count)
    {
        _services.Add("One");

        Assert.Throws<ArgumentOutOfRangeException>(() => Top().First(count));
    }

    [Fact]
    public void passes_on_the_stores_exception_when_the_tasks_cannot_be_read()
    {
        var failure = new InvalidOperationException("The tasks can't be read.");
        var top = TopTasks.Create(new FakeTaskStore { Failure = failure }, _services.Contacts, _services.Log.CreateLogger());

        var thrown = Assert.Throws<InvalidOperationException>(() => top.First(3));

        Assert.Same(failure, thrown);
    }
}

[Unit]
public sealed class TopTasks_announcing_changes
{
    private readonly TaskViewTestServices _services = new();

    private (ITopTasks Top, Func<int> Raised) Watched()
    {
        var top = TopTasks.Create(_services.Tasks, _services.Contacts, _services.Log.CreateLogger());
        var raised = 0;
        top.Changed += (_, _) => Interlocked.Increment(ref raised);
        return (top, () => Volatile.Read(ref raised));
    }

    [Fact]
    public void raises_changed_after_the_tasks_change()
    {
        var (_, raised) = Watched();

        _services.Add("New task");

        Assert.True(raised() > 0);
    }

    [Fact]
    public void raises_changed_after_the_contacts_change()
    {
        _services.UseContacts(TaskViewTestServices.Ana());
        var (_, raised) = Watched();

        _services.ChangeContacts(TaskViewTestServices.Ana("Ana Maria Pop"));

        Assert.True(raised() > 0);
    }

    [Fact]
    public void raises_nothing_before_anything_changes()
    {
        var (_, raised) = Watched();

        Assert.Equal(0, raised());
    }
}
