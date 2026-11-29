using System.Globalization;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>The words both apps show for the sync status.</summary>
[Unit]
public sealed class SyncStatusTextTests
{
    private static string Lines(params string[] lines) => string.Join(Environment.NewLine, lines);

    [Fact]
    public void The_last_sync_line_says_not_synced_yet_when_there_was_no_success()
    {
        Assert.Equal("Not synced yet.", SyncStatusText.LastSync(new FakeSyncStatus()));
    }

    [Fact]
    public void The_last_sync_line_shows_the_last_success_in_local_time()
    {
        var at = new DateTimeOffset(2038, 2, 1, 12, 0, 0, TimeSpan.Zero);

        var text = SyncStatusText.LastSync(new FakeSyncStatus { LastSuccessfulSync = at });

        Assert.Equal($"Last successful sync: {at.LocalDateTime.ToString("g", CultureInfo.CurrentCulture)}", text);
    }

    [Fact]
    public void The_last_sync_line_is_only_that_line_whatever_else_the_status_says()
    {
        var text = SyncStatusText.LastSync(new FakeSyncStatus
        {
            HasPendingChanges = true, State = SyncState.Error, Details = "Host unreachable",
            SkippedFiles = [new FakeSkippedFile("tasks/a.json", "Unreadable.")],
        });

        Assert.Equal("Not synced yet.", text);
    }

    [Fact]
    public void A_status_with_nothing_more_to_say_has_no_details()
    {
        Assert.Null(SyncStatusText.Details(new FakeSyncStatus { LastSuccessfulSync = DateTimeOffset.UnixEpoch }));
    }

    [Fact]
    public void The_details_say_when_changes_wait_to_be_synced()
    {
        var text = SyncStatusText.Details(new FakeSyncStatus { HasPendingChanges = true });

        Assert.Equal("Changes wait to be synced.", text);
    }

    [Fact]
    public void The_details_list_each_skipped_file_with_its_reason()
    {
        var text = SyncStatusText.Details(new FakeSyncStatus
        {
            SkippedFiles = [new FakeSkippedFile("tasks/a.json", "Unreadable."), new FakeSkippedFile("tasks/b.json", "Newer format.")],
        });

        Assert.Equal(Lines("Skipped tasks/a.json: Unreadable.", "Skipped tasks/b.json: Newer format."), text);
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public void The_details_of_a_failing_status_show_why_it_fails(SyncState state)
    {
        var text = SyncStatusText.Details(new FakeSyncStatus { State = state, Details = "Host unreachable" });

        Assert.Equal("Host unreachable", text);
    }

    [Fact]
    public void The_details_list_pending_changes_the_failure_and_each_skipped_file_one_per_line()
    {
        var text = SyncStatusText.Details(new FakeSyncStatus
        {
            HasPendingChanges = true, State = SyncState.Offline, Details = "Host unreachable",
            SkippedFiles = [new FakeSkippedFile("tasks/a.json", "Unreadable."), new FakeSkippedFile("tasks/b.json", "Newer format.")],
        });

        Assert.Equal(
            Lines(
                "Changes wait to be synced.", "Host unreachable",
                "Skipped tasks/a.json: Unreadable.", "Skipped tasks/b.json: Newer format."),
            text);
    }

    [Theory]
    [InlineData(SyncState.Idle)]
    [InlineData(SyncState.Working)]
    public void Details_of_a_status_that_is_not_failing_are_left_out_of_the_details(SyncState state)
    {
        Assert.Null(SyncStatusText.Details(new FakeSyncStatus { State = state, Details = "Old news" }));
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public void A_failing_status_without_details_adds_no_detail_line(SyncState state)
    {
        Assert.Null(SyncStatusText.Details(new FakeSyncStatus { State = state, Details = null }));
    }

    [Theory]
    [InlineData(SyncState.Error, true)]
    [InlineData(SyncState.Offline, true)]
    [InlineData(SyncState.Idle, false)]
    [InlineData(SyncState.Working, false)]
    public void Only_the_Error_and_Offline_states_count_as_a_failure(SyncState state, bool failure)
    {
        Assert.Equal(failure, SyncStatusText.IsFailure(new FakeSyncStatus { State = state }));
    }
}
