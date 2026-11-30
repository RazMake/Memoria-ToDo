using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What WorkManager is told when a run ends: it's done, or it should run again with a growing wait.</summary>
internal enum BackgroundResult
{
    Done,
    Retry,
}

/// <summary>
/// One run of background work, on WorkManager's thread. It waits up to 30 seconds for Sync's first setup notice, skips on
/// a phone that isn't configured, and for the periodic sync in battery saver, and otherwise asks Sync for one pass, which
/// joins a pass already running. A push asks for a retry while its pass fails and changes still wait. A stop from
/// WorkManager ends the run with <see cref="OperationCanceledException"/>, and never stops Sync.
/// </summary>
internal sealed class BackgroundRun(ISyncService sync, IPowerState power, FirstSetupNotice notice, Serilog.ILogger logger)
{
    private static readonly TimeSpan NoticeWait = TimeSpan.FromSeconds(30);

    public async Task<BackgroundResult> RunAsync(BackgroundWork work, CancellationToken stopped)
    {
        logger.Debug("The background work {Work} starts a run", work.Name);
        if (work.SkipsInBatterySaver && power.IsBatterySaverOn)
        {
            logger.Information("The background work {Work} skips this run since the phone is in battery saver", work.Name);
            return BackgroundResult.Done;
        }

        if (!await notice.WaitAsync(NoticeWait, stopped))
        {
            var result = work.RetriesFailures ? BackgroundResult.Retry : BackgroundResult.Done;
            logger.Warning(
                "Sync didn't say whether the phone is configured within {Seconds} seconds, so the background work {Work} skips this run",
                NoticeWait.TotalSeconds,
                work.Name);
            logger.Debug("The background work {Work} ends with {Result}, since no setup notice came in time", work.Name, result);
            return result;
        }

        if (!sync.Setup.State.IsConfigured)
        {
            logger.Information("The background work {Work} skips this run since the phone isn't configured", work.Name);
            return BackgroundResult.Done;
        }

        ISyncStatus status;
        try
        {
            // Sync's pass isn't stopped with this run: only this wait ends, as the pass belongs to Sync.
            status = await sync.SyncNowAsync(stopped).WaitAsync(stopped);
        }
        catch (OperationCanceledException) when (stopped.IsCancellationRequested)
        {
            logger.Debug("WorkManager stopped the background work {Work} while it waited for the sync pass", work.Name);
            throw;
        }
        catch (Exception failure)
        {
            logger.Error(failure, "The background work {Work} couldn't ask for a sync pass", work.Name);
            return BackgroundResult.Done;
        }

        var failed = status.State is SyncState.Error or SyncState.Offline;
        var outcome = work.RetriesFailures && failed && status.HasPendingChanges ? BackgroundResult.Retry : BackgroundResult.Done;
        logger.Information("The background work {Work} ran a sync pass that ended as {State}", work.Name, status.State);
        logger.Debug(
            "The background work {Work} ends with {Result}, with changes waiting: {Waiting}", work.Name, outcome, status.HasPendingChanges);
        return outcome;
    }
}
