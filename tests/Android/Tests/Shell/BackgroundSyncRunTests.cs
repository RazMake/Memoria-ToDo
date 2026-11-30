using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>
/// A run of the periodic sync, <c>memoria-sync</c>, which WorkManager starts every few hours. The run waits for Sync's
/// first setup notice, skips on a phone that isn't configured or is in battery saver, otherwise asks Sync for one pass
/// and finishes. Whatever the pass does, the next run is the retry. A stop from WorkManager makes the run throw
/// <see cref="OperationCanceledException"/>.
/// </summary>
[Unit, Collection(EntryServicesCollection.Name)]
public sealed class BackgroundRun_of_the_periodic_sync
{
    private static readonly TimeSpan NoticeWait = TimeSpan.FromSeconds(30);

    private static Task<BackgroundResult> Run(ShellWorld world) =>
        Stopping(world, TestContext.Current.CancellationToken);

    private static Task<BackgroundResult> Stopping(ShellWorld world, CancellationToken stop) =>
        world.Background.RunAsync(BackgroundWork.PeriodicSync, stop);

    [Fact]
    public async Task asks_sync_for_one_pass_and_is_done()
    {
        var world = new ShellWorld(configured: true);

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
        Assert.Equal(1, world.Sync.SyncCount);

        pass.SetResult(new FakeSyncStatus());
        Assert.Equal(BackgroundResult.Done, await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData(SyncState.Error)]
    [InlineData(SyncState.Offline)]
    public async Task is_done_when_the_pass_fails_since_the_next_run_is_the_retry(SyncState state)
    {
        var world = new ShellWorld(configured: true);
        world.Sync.SyncOperation = _ => Task.FromResult<ISyncStatus>(new FakeSyncStatus { State = state, HasPendingChanges = true });
        var logged = world.Log.Events.Count;

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        // Sync logs its own failure, so Shell adds no problem entry for it.
        world.Log.After(logged).AssertNoProblems();
    }

    [Fact]
    public async Task is_done_and_logs_an_error_with_the_exception_when_asking_for_the_pass_throws()
    {
        var world = new ShellWorld(configured: true);
        var failure = new InvalidOperationException("no pass");
        world.Sync.SyncOperation = _ => throw failure;
        var logged = world.Log.Events.Count;

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.True(world.Log.After(logged).SingleAt(LogEventLevel.Error).HasException(failure));
    }

    [Fact]
    public async Task skips_in_battery_saver_and_is_done_with_one_information_entry()
    {
        var world = new ShellWorld(configured: true);
        world.Power.IsBatterySaverOn = true;
        var logged = world.Log.Events.Count;

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(0, world.Sync.SyncCount);
        var entries = world.Log.After(logged);
        entries.AssertNoProblems();
        Assert.Single(entries, entry => entry.Level == LogEventLevel.Information);
    }

    [Fact]
    public async Task asks_whether_the_phone_is_in_battery_saver_at_each_run_and_not_when_connected()
    {
        var world = new ShellWorld(configured: true);
        world.Power.IsBatterySaverOn = true;
        await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.Equal(0, world.Sync.SyncCount);

        world.Power.IsBatterySaverOn = false;
        await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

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
    public async Task runs_once_the_phone_has_become_configured()
    {
        var world = new ShellWorld(configured: false);
        await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        Assert.Equal(0, world.Sync.SyncCount);

        world.SetupChanges(configured: true);
        await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(1, world.Sync.SyncCount);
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
    public async Task skips_when_the_notice_that_comes_says_the_phone_is_not_configured()
    {
        var world = new ShellWorld(configured: false, holdSyncNotice: true);
        var run = Run(world);

        world.SetupChanges(configured: false);
        var result = await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(0, world.Sync.SyncCount);
    }

    [Fact]
    public async Task skips_with_a_warning_when_no_notice_comes_within_30_seconds()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        var logged = world.Log.Events.Count;
        var run = Run(world);
        await world.Time.WaitForActiveTimerAsync();

        world.Time.Advance(NoticeWait - TimeSpan.FromMilliseconds(1));
        Assert.False(run.IsCompleted);
        world.Log.After(logged).AssertNoProblems();

        world.Time.Advance(TimeSpan.FromMilliseconds(1));
        var result = await run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(0, world.Sync.SyncCount);
        Assert.Single(world.Log.After(logged), entry => entry.Level == LogEventLevel.Warning);
    }

    [Fact]
    public async Task does_not_wait_again_once_sync_has_told()
    {
        var world = new ShellWorld(configured: true);

        var result = await Run(world).WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

        Assert.Equal(BackgroundResult.Done, result);
        Assert.Equal(0, world.Time.ActiveTimerCount);
    }

    [Fact]
    public async Task stops_waiting_for_the_notice_when_workmanager_stops_it_without_a_warning()
    {
        var world = new ShellWorld(configured: true, holdSyncNotice: true);
        using var stop = new CancellationTokenSource();
        var logged = world.Log.Events.Count;
        var run = Stopping(world, stop.Token);
        await world.Time.WaitForActiveTimerAsync();

        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken));
        Assert.Equal(0, world.Sync.SyncCount);
        world.Log.After(logged).AssertNoProblems();
    }

    [Fact]
    public async Task stops_waiting_for_the_pass_when_workmanager_stops_it_and_never_stops_sync()
    {
        var world = new ShellWorld(configured: true);
        world.Sync.SyncOperation = _ => new TaskCompletionSource<ISyncStatus>().Task;
        using var stop = new CancellationTokenSource();
        var run = Stopping(world, stop.Token);
        Assert.Equal(1, world.Sync.SyncCount);

        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken));
        Assert.Equal(0, world.Sync.StopCount);
        Assert.Equal(0, world.Sync.DisposeCount);
    }
}
