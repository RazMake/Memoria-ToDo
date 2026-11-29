using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>Pulling the list down starts a sync, and Task View shows how sync is doing while it fails or is offline.</summary>
[Unit]
[Collection(TaskViewServicesCollection.Name)]
public sealed class TaskViewSync_pulling_down_and_showing_status
{
    private readonly TaskViewTestServices _s = new();
    private int _settingsOpened;

    private TaskViewSync Started()
    {
        _s.Screen(settings: () => _settingsOpened++);
        var sync = TaskViewServices.Current.Get().Sync;
        sync.Start(action => action());
        return sync;
    }

    private static FakeSyncStatus Failed(string details) =>
        new() { State = SyncState.Error, Failure = SyncFailure.Connection, Details = details };

    [Fact]
    public async Task a_pull_requests_one_sync_pass()
    {
        var sync = Started();

        await sync.PullAsync();

        Assert.Equal(1, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task a_pull_while_a_pass_runs_waits_for_it_and_starts_no_second_pass()
    {
        var sync = Started();
        var pass = new TaskCompletionSource<ISyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        _s.Sync.SyncOperation = _ => pass.Task;
        var first = sync.PullAsync();

        var second = sync.PullAsync();
        pass.SetResult(_s.Sync.Status);
        await Task.WhenAll(first, second);

        Assert.Equal(1, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task a_pull_while_a_pass_started_elsewhere_runs_starts_no_pass()
    {
        var sync = Started();
        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Working });

        await sync.PullAsync();

        Assert.Equal(0, _s.Sync.SyncCount);
    }

    [Fact]
    public async Task shows_the_spinner_while_the_requested_pass_runs_and_hides_it_after()
    {
        var sync = Started();
        var pass = new TaskCompletionSource<ISyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        _s.Sync.SyncOperation = _ => pass.Task;
        Assert.False(sync.Refreshing);

        var pulling = sync.PullAsync();
        Assert.True(sync.Refreshing);
        pass.SetResult(_s.Sync.Status);
        await pulling;

        Assert.False(sync.Refreshing);
    }

    [Fact]
    public async Task hides_the_spinner_when_the_pass_fails()
    {
        var sync = Started();
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(Failed("Can't reach the host"));

        await sync.PullAsync();

        Assert.False(sync.Refreshing);
    }

    [Fact]
    public void shows_no_status_line_while_sync_works_without_problems()
    {
        var sync = Started();

        Assert.Null(sync.StatusLine);
    }

    [Fact]
    public void shows_why_sync_fails_then_the_last_successful_sync()
    {
        var sync = Started();

        _s.Sync.Publish(new FakeSyncStatus
        {
            State = SyncState.Error,
            Failure = SyncFailure.Connection,
            Details = "The host rejected the key",
            LastSuccessfulSync = new DateTimeOffset(2026, 11, 20, 13, 5, 0, TimeSpan.Zero),
        });

        Assert.NotNull(sync.StatusLine);
        Assert.Contains("The host rejected the key", sync.StatusLine);
        Assert.Contains("Last successful sync:", sync.StatusLine);
        Assert.True(sync.StatusLine.IndexOf("The host rejected the key", StringComparison.Ordinal)
            < sync.StatusLine.IndexOf("Last successful sync:", StringComparison.Ordinal));
    }

    [Fact]
    public void shows_that_the_host_cannot_be_reached_while_offline()
    {
        var sync = Started();

        _s.Sync.Publish(new FakeSyncStatus { State = SyncState.Offline, Details = "Can't reach the host" });

        Assert.Contains("Can't reach the host", sync.StatusLine);
    }

    [Fact]
    public void hides_the_status_line_when_a_sync_succeeds()
    {
        var sync = Started();
        _s.Sync.Publish(Failed("Pass failed"));

        _s.Sync.Publish(new FakeSyncStatus { LastSuccessfulSync = DateTimeOffset.UtcNow });

        Assert.Null(sync.StatusLine);
    }

    [Fact]
    public void shows_no_status_line_until_the_phone_is_configured()
    {
        _s.Sync.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        var sync = Started();

        _s.Sync.Publish(Failed("Pass failed"));

        Assert.Null(sync.StatusLine);
    }

    [Fact]
    public void shows_the_status_line_once_the_phone_becomes_configured()
    {
        _s.Sync.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        var sync = Started();
        _s.Sync.Publish(Failed("Pass failed"));

        _s.Sync.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = true });

        Assert.Contains("Pass failed", sync.StatusLine);
    }

    [Fact]
    public void tapping_the_status_line_opens_settings()
    {
        var sync = Started();
        _s.Sync.Publish(Failed("Pass failed"));

        sync.StatusTapped();

        Assert.Equal(1, _settingsOpened);
    }

    [Fact]
    public async Task a_failed_pull_shows_its_reason_in_the_status_line()
    {
        var sync = Started();
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(Failed("Pull failed: bad key"));

        await sync.PullAsync();

        Assert.Contains("Pull failed: bad key", sync.StatusLine);
    }

    [Fact]
    public async Task a_pull_that_throws_shows_the_exception_message_and_does_not_throw()
    {
        var sync = Started();
        _s.Sync.SyncOperation = _ => Task.FromException<ISyncStatus>(new IOException("Disk is full"));

        await sync.PullAsync();

        Assert.Contains("Disk is full", sync.StatusLine);
    }

    [Fact]
    public async Task a_phone_that_is_not_ready_shows_sync_reason()
    {
        var sync = Started();
        _s.Sync.NotReady = new SyncNotReadyException("This device has no key yet.");

        await sync.PullAsync();

        Assert.Contains("This device has no key yet.", sync.StatusLine);
        Assert.False(sync.Refreshing);
    }

    [Fact]
    public async Task a_pull_that_fails_because_sync_is_not_ready_shows_sync_reason_even_before_the_phone_is_configured()
    {
        _s.Sync.SetupControl.Publish(new FakeSyncSetupState { IsConfigured = false });
        var sync = Started();
        _s.Sync.NotReady = new SyncNotReadyException("This device has no key yet.");

        await sync.PullAsync();

        Assert.Contains("This device has no key yet.", sync.StatusLine);
        Assert.False(sync.Refreshing);
    }

    [Fact]
    public async Task a_new_pull_clears_the_reason_of_the_last_failed_one()
    {
        var sync = Started();
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(Failed("First failed"));
        await sync.PullAsync();
        _s.Sync.Publish(new FakeSyncStatus());
        _s.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(new FakeSyncStatus());

        await sync.PullAsync();

        Assert.Null(sync.StatusLine);
    }

    [Fact]
    public async Task logs_each_pull_at_information()
    {
        var sync = Started();

        await sync.PullAsync();
        await sync.PullAsync();

        Assert.Equal(2, _s.Log.Events.At(LogEventLevel.Information).Count);
    }

    [Fact]
    public void tells_the_screen_when_the_status_changes_and_stops_after_stop()
    {
        var sync = Started();
        var changed = 0;
        sync.Changed += (_, _) => changed++;

        _s.Sync.Publish(Failed("Pass failed"));
        Assert.True(changed > 0);
        sync.Stop();
        changed = 0;
        _s.Sync.Publish(new FakeSyncStatus());

        Assert.Equal(0, changed);
        Assert.Equal(0, _s.Sync.StatusSubscriberCount);
    }
}
