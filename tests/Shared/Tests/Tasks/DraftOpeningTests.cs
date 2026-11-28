using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Core;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Tasks.Tests;

/// <summary>The draft an Add screen opens with, and the message it shows.</summary>
[Unit]
public class DraftOpeningTests
{
    private const string UnreadableMessage = "The kept draft couldn't be loaded, so Add opened empty.";

    private readonly TasksOverFakeFiles _world = new("DraftOpeningTests");
    private readonly InMemoryLogSink _log = new();

    public DraftOpeningTests() => _world.UseRepository();

    [Fact]
    public void Opens_with_the_kept_draft_and_no_message()
    {
        var kept = _world.Tasks.StartDraft() with { Title = "Buy milk", Description = "2 liters", Tags = ["home"] };
        _world.Tasks.KeepDraft(kept);

        var opened = DraftOpening.Open(_world.Tasks, _log.CreateLogger());

        Assert.Equal("", opened.Message);
        Assert.Equal(kept.TaskId, opened.Draft.TaskId);
        Assert.Equal("Buy milk", opened.Draft.Title);
        Assert.Equal("2 liters", opened.Draft.Description);
        Assert.Equal(["home"], opened.Draft.Tags);
        _log.Events.AssertNoProblems();
    }

    [Fact]
    public void Opens_with_a_started_draft_and_no_message_when_none_is_kept()
    {
        var opened = DraftOpening.Open(_world.Tasks, _log.CreateLogger());

        Assert.Equal("", opened.Message);
        Assert.Equal("", opened.Draft.Title);
        Assert.NotEqual("", opened.Draft.TaskId);
        _log.Events.AssertNoProblems();
    }

    [Fact]
    public void Opens_with_a_started_draft_and_says_so_when_the_kept_draft_cannot_be_read()
    {
        _world.KeepUnreadableDraft();

        var opened = DraftOpening.Open(_world.Tasks, _log.CreateLogger());

        Assert.Equal(UnreadableMessage, opened.Message);
        Assert.Equal("", opened.Draft.Title);
        Assert.NotEqual("", opened.Draft.TaskId);
    }

    [Fact]
    public void Logs_a_draft_that_cannot_be_read_once_at_Error_with_its_exception()
    {
        _world.KeepUnreadableDraft();

        DraftOpening.Open(_world.Tasks, _log.CreateLogger());

        var entry = Assert.Single(_log.Events, e => e.Level == LogEventLevel.Error);
        Assert.IsType<InvalidDataException>(entry.Exception);
    }

    [Fact]
    public void Leaves_a_draft_that_cannot_be_read_on_disk()
    {
        _world.KeepUnreadableDraft();

        DraftOpening.Open(_world.Tasks, _log.CreateLogger());

        Assert.Equal("not a draft"u8.ToArray(), _world.Files.ReadFile(_world.DraftFile));
    }

    [Fact]
    public void Rejects_missing_tasks_or_logger()
    {
        Assert.Equal("tasks", Assert.Throws<ArgumentNullException>(() => DraftOpening.Open(null!, Logger.None)).ParamName);
        Assert.Equal("logger", Assert.Throws<ArgumentNullException>(() => DraftOpening.Open(_world.Tasks, null!)).ParamName);
    }
}
