using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// <see cref="ISyncService.RequestSync"/>: an automatic pass for the expected selected clone, without the local-save delay.
/// It coalesces requests, queues a fresh follow-up behind a running pass, drops a request for a folder that is no longer
/// selected, and leaves the manual, local-save, and periodic triggers as they were.
/// </summary>
[Unit]
public sealed class RequestSyncTests
{
    private static readonly TimeSpan Debounce = TimeSpan.FromSeconds(5);
    private static readonly string OtherFolder = Path.GetFullPath("other-clone");

    private readonly SyncFixture f = new();

    private static LogEvent[] Starts(IEnumerable<LogEvent> entries) => [.. entries.Where(e => e.Property("Trigger") is not null)];

    private static string[] TriggersOf(IEnumerable<LogEvent> entries) => [.. Starts(entries).Select(e => e.Property("Trigger")!.ToString()!)];

    // Stopping ends every pass that could still start, so what was started is all there will be.
    private static Task StoppedAsync(ISyncService sync) => sync.StopAsync(CancellationToken.None).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

    // Idle service with one running held pass that the test ends.
    private async Task<(ISyncService Sync, FakeGitOperations.PassScript Running)> WithRunningPassAsync()
    {
        var sync = await f.StartedAndSettledAsync();
        var running = f.Git.ScriptPass();
        sync.RequestSync(f.CloneFolder);
        await running.HasStarted;
        return (sync, running);
    }

    // Starting

    [Fact]
    public async Task Starts_a_pass_at_once_without_waiting_for_the_local_save_delay()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var next = f.Git.ScriptPass();

        sync.RequestSync(f.CloneFolder);
        await next.HasStarted;

        Assert.Equal(2, f.Git.PassesStarted);
        Assert.Equal(0, f.Time.ActiveTimerCount);
        next.Complete();
    }

    [Fact]
    public async Task Logs_the_start_of_the_automatic_pass_at_information()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var next = f.Git.ScriptPass();
        var before = f.Logs.Events.Count;

        sync.RequestSync(f.CloneFolder);
        await next.HasStarted;

        var start = Assert.Single(Starts(f.Logs.After(before)));
        Assert.Equal(LogEventLevel.Information, start.Level);
        next.Complete();
    }

    [Fact]
    public async Task Publishes_the_working_state_and_then_the_success_of_the_pass()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var next = f.Git.ScriptPass();
        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        sync.StatusChanged += (_, _) =>
        {
            if (sync.Status.State == SyncState.Idle)
                finished.TrySetResult();
        };

        sync.RequestSync(f.CloneFolder);
        await next.HasStarted;
        Assert.Equal(SyncState.Working, sync.Status.State);
        next.Complete();
        await finished.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Null(sync.Status.Failure);
    }

    // A request during a pass

    [Fact]
    public async Task Queues_a_fresh_pass_after_the_running_one_and_never_counts_the_running_pass_as_covering_it()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var followUp = f.Git.ScriptPass();

        sync.RequestSync(f.CloneFolder);

        Assert.Equal(2, f.Git.PassesStarted);
        running.Complete();
        await followUp.HasStarted;
        Assert.Equal(3, f.Git.PassesStarted);
        Assert.Equal(1, f.Git.MaxConcurrentPasses);
        followUp.Complete();
    }

    [Fact]
    public async Task Coalesces_requests_made_before_the_follow_up_starts_into_one_pass()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var followUp = f.Git.ScriptPass();

        sync.RequestSync(f.CloneFolder);
        sync.RequestSync(f.CloneFolder);
        sync.RequestSync(f.CloneFolder);
        running.Complete();
        await followUp.HasStarted;
        followUp.Complete();
        await StoppedAsync(sync);

        Assert.Equal(3, f.Git.PassesStarted);
    }

    // Obsolete folders

    [Fact]
    public async Task Drops_a_request_for_a_folder_that_is_not_the_selected_clone_and_starts_no_pass()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var held = f.Git.ScriptPass();
        var before = f.Logs.Events.Count;

        sync.RequestSync(OtherFolder);
        var joined = sync.SyncNowAsync(CancellationToken.None);
        await held.HasStarted;
        held.Complete();
        await joined.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        await StoppedAsync(sync);

        Assert.Equal(["Manual"], TriggersOf(f.Logs.After(before)));
        Assert.Equal(2, f.Git.PassesStarted);
    }

    [Fact]
    public async Task Drops_a_queued_request_when_the_selection_changes_before_the_pass_starts()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var before = f.Logs.Events.Count;

        sync.RequestSync(f.CloneFolder);
        f.Git.SeedClone(OtherFolder, f.Address);
        f.Tasks.RepositoryFolder = OtherFolder;
        running.Complete();
        await StoppedAsync(sync);

        Assert.Equal(2, f.Git.PassesStarted);
        Assert.Empty(Starts(f.Logs.After(before)));
    }

    [Fact]
    public async Task Still_syncs_for_a_manual_sync_that_joined_the_pass_of_a_dropped_request()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var followUp = f.Git.ScriptPass();
        sync.RequestSync(f.CloneFolder);
        var joined = sync.SyncNowAsync(CancellationToken.None);
        f.Git.SeedClone(OtherFolder, f.Address);
        f.Tasks.RepositoryFolder = OtherFolder;

        running.Complete();
        await followUp.HasStarted;
        followUp.Complete();
        var status = await joined.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(3, f.Git.PassesStarted);
        Assert.Equal(SyncState.Idle, status.State);
    }

    // Unchanged triggers

    [Fact]
    public async Task A_manual_sync_during_a_running_pass_joins_the_queued_automatic_follow_up_and_starts_no_other_pass()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var followUp = f.Git.ScriptPass();
        sync.RequestSync(f.CloneFolder);

        var joined = sync.SyncNowAsync(CancellationToken.None);
        running.Complete();
        await followUp.HasStarted;
        Assert.False(joined.IsCompleted);
        followUp.Complete();
        await joined.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(3, f.Git.PassesStarted);
    }

    [Fact]
    public async Task A_local_save_during_an_automatic_pass_still_waits_the_full_delay_after_the_pass_ends()
    {
        var (sync, running) = await WithRunningPassAsync();
        await using var _ = sync;
        var edit = f.Git.ScriptPass();

        f.Tasks.RaiseLocalSaved();
        // A joined manual sync ends only after the pass has ended and the scheduler has armed the delay again.
        var ended = sync.SyncNowAsync(CancellationToken.None);
        running.Complete();
        await ended.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        f.Time.Advance(Debounce - TimeSpan.FromSeconds(1));
        Assert.Equal(2, f.Git.PassesStarted);
        f.Time.Advance(TimeSpan.FromSeconds(1));

        await edit.HasStarted;
        Assert.Equal(3, f.Git.PassesStarted);
        edit.Complete();
    }

    [Fact]
    public async Task Syncs_again_when_the_periodic_interval_elapses_after_an_automatic_pass()
    {
        var interval = TimeSpan.FromMinutes(10);
        await using var sync = await f.StartedAndSettledAsync(interval);
        var automatic = f.Git.ScriptPass();
        sync.RequestSync(f.CloneFolder);
        await automatic.HasStarted;
        var periodic = f.Git.ScriptPass();

        automatic.Complete();
        await f.Time.WaitForActiveTimerAsync();
        f.Time.Advance(interval - TimeSpan.FromSeconds(1));
        Assert.Equal(2, f.Git.PassesStarted);
        f.Time.Advance(TimeSpan.FromSeconds(1));

        await periodic.HasStarted;
        periodic.Complete();
    }

    // Failures

    [Fact]
    public async Task A_failed_automatic_pass_publishes_the_failure_and_retries_after_30_seconds()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var failing = f.Git.ScriptPass();
        sync.RequestSync(f.CloneFolder);
        await failing.HasStarted;
        var retry = f.Git.ScriptPass();

        failing.Fail(new GitFailureException(SyncFailure.Connection, "Offline."));
        await f.Time.WaitForActiveTimerAsync();

        Assert.Equal(SyncFailure.Connection, sync.Status.Failure);
        Assert.Equal(SyncState.Offline, sync.Status.State);
        f.Time.Advance(TimeSpan.FromSeconds(30));
        await retry.HasStarted;
        retry.Complete();
    }

    // A clone being prepared

    [Fact]
    public async Task Drops_a_request_for_the_new_clone_while_it_is_prepared_and_not_yet_selected()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var newFolder = Path.GetFullPath("new-clone");
        var preparing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clone = sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            newFolder,
            async (_, _) =>
            {
                preparing.SetResult();
                await release.Task;
            },
            CancellationToken.None);
        await preparing.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        var before = f.Logs.Events.Count;

        sync.RequestSync(newFolder);
        release.SetResult();
        await clone.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        await StoppedAsync(sync);

        Assert.Equal([newFolder], f.Selection.Selected);
        Assert.Equal(1, f.Git.PassesStarted);
        Assert.Empty(Starts(f.Logs.After(before)));
    }

    [Fact]
    public async Task A_pass_requested_while_a_clone_is_prepared_never_runs_on_the_unfinished_clone()
    {
        await using var sync = await f.StartedAndSettledAsync();
        var newFolder = Path.GetFullPath("new-clone");
        var preparing = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var clone = sync.Setup.CloneAsync(
            SyncFixture.ScpAddress,
            newFolder,
            async (_, _) =>
            {
                preparing.SetResult();
                await release.Task;
            },
            CancellationToken.None);
        await preparing.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        sync.RequestSync(f.CloneFolder);

        Assert.Equal(1, f.Git.PassesStarted);
        release.SetResult();
        await clone.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
    }
}
