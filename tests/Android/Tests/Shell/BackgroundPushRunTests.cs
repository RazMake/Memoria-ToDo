using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// A run of the push after leaving, <c>memoria-push</c>. It asks Sync for one pass, and asks WorkManager to retry while
/// the pass fails and changes still wait. A stop from WorkManager makes the run throw
/// <see cref="OperationCanceledException"/>, and WorkManager retries a stopped push itself.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class BackgroundRun_of_the_push_after_leaving
{
    private static Task<BackgroundResult> Run(ShellWorld world) =>
        Stopping(world, TestContext.Current.CancellationToken);

    private static Task<BackgroundResult> Stopping(ShellWorld world, CancellationToken stop) =>
        world.Background.RunAsync(BackgroundWork.Push, stop);

    private static ShellWorld WorldWherePassEnds(SyncState state, bool changesWait)
    {
        var world = new ShellWorld(configured: true);
        world.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(new FakeSyncStatus { State = state, HasPendingChanges = changesWait });
        return world;
    }

    [Fact]
    public async Task asks_sync_for_one_pass_and_is_done_when_it_succeeds()
    {
        var world = WorldWherePassEnds(SyncState.Idle, changesWait: false);

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(1, world.Sync.SyncCount);
    }

    [Fact]
    public async Task is_not_done_until_the_pass_has_ended()
    {
        var world = new ShellWorld(configured: true);
        var pass = new TaskCompletionSource<ISyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        world.Sync.SyncOperation = _ => pass.Task;

        var run = Run(world);

        Assert.False(run.IsCompleted);
        pass.SetResult(new FakeSyncStatus());
        Assert.Equal(BackgroundResult.Done, await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public async Task asks_for_a_retry_while_the_pass_fails_and_changes_still_wait(SyncState state)
    {
        var world = WorldWherePassEnds(state, changesWait: true);

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Retry, result);
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public async Task is_done_when_the_pass_fails_but_no_changes_wait(SyncState state)
    {
        var world = WorldWherePassEnds(state, changesWait: false);

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
    }

    [Fact]
    public async Task is_done_when_the_pass_succeeds_even_if_a_later_change_waits()
    {
        var world = WorldWherePassEnds(SyncState.Idle, changesWait: true);

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
    }

    [Fact]
    public async Task still_asks_for_a_pass_in_battery_saver()
    {
        var world = WorldWherePassEnds(SyncState.Idle, changesWait: false);
        world.Power.IsBatterySaverOn = true;

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(1, world.Sync.SyncCount);
    }

    [Fact]
    public async Task skips_on_a_phone_that_is_not_configured_and_is_done_with_one_information_entry()
    {
        var world = new ShellWorld(configured: false);
        var logged = world.Log.Events.Count;

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(0, world.Sync.SyncCount);
        var entries = world.Log.After(logged);
        entries.AssertNoProblems();
        Assert.Single(entries, entry => entry.Level == LogEventLevel.Information);
    }

    [Fact]
    public async Task waits_for_sync_to_tell_whether_the_phone_is_configured_then_asks_for_a_pass()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);

        var run = Run(world);

        Assert.False(run.IsCompleted);
        Assert.Equal(0, world.Sync.SyncCount);

        world.SetupChanges(configured: true);
        var result = await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(1, world.Sync.SyncCount);
    }

    [Fact]
    public async Task logs_a_warning_and_asks_for_a_retry_when_no_notice_comes_within_30_seconds()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        var logged = world.Log.Events.Count;
        var run = Run(world);
        await world.Time.WaitForActiveTimerAsync();

        world.Time.Advance(TimeSpan.FromSeconds(30) - TimeSpan.FromMilliseconds(1));
        Assert.False(run.IsCompleted);
        world.Log.After(logged).AssertNoProblems();

        world.Time.Advance(TimeSpan.FromMilliseconds(1));
        var result = await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Retry, result);
        Assert.Equal(0, world.Sync.SyncCount);
        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task stops_waiting_for_the_pass_when_workmanager_stops_it_and_never_stops_sync()
    {
        var world = new ShellWorld(configured: true);
        world.Sync.SyncOperation = _ => new TaskCompletionSource<ISyncStatus>().Task;
        using var stop = new CancellationTokenSource();
        var run = Stopping(world, stop.Token);

        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken));
        Assert.Equal(0, world.Sync.StopCount);
    }
}
