using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Starts Sync when the process's first screen starts, since Sync's start runs a pass then, and asks it for a pass when
/// the user comes back to the app on a configured phone: a screen starting when none was started, other than that first
/// start and the start of a screen Android recreated. When the last started screen stops while changes wait, it
/// schedules the push. Android reports starts and stops on the main thread.
/// </summary>
internal sealed class ComingBack(
    StartedScreens screens, Action startSync, ISyncSetup setup, SyncRequests requests, Func<bool> changesWait,
    IWorkScheduler scheduler, Serilog.ILogger logger)
{
    public void ScreenStarted()
    {
        switch (screens.Started())
        {
            case ScreenStart.Recreated:
                logger.Debug("A screen started again after Android recreated it, which isn't the user coming back");
                return;
            case ScreenStart.First:
                logger.Information("The first screen started, so sync starts");
                startSync();
                return;
            case ScreenStart.Another:
                return;
        }

        if (!setup.State.IsConfigured)
        {
            logger.Debug("The user came back to the app, and no sync pass is asked for since the phone isn't configured");
            return;
        }

        logger.Debug("Asking for a sync pass because the user came back to the app");
        _ = requests.SyncAsync();
    }

    /// <summary>
    /// A screen stopped. When Android stops it to recreate it, it still counts as started: the new instance's start
    /// that follows replaces it and isn't counted. When the last started screen stops, the user has left the app, and
    /// the push is scheduled if changes wait.
    /// </summary>
    public void ScreenStopped(bool recreating)
    {
        if (screens.Stopped(recreating))
        {
            if (changesWait())
            {
                scheduler.Schedule(BackgroundWork.Push);
            }
            else
            {
                logger.Debug("The user left the app with no changes waiting, so no push is scheduled");
            }
        }
    }
}
