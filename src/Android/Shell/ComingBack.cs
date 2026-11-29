using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Asks Sync for a pass when the user comes back to the app on a configured phone. It counts the app's started screens,
/// and a screen starting when none was showing is a coming back, except the very first start of the process, since
/// Sync's own start runs a pass then, and the start of a screen Android recreated. Android reports starts and stops on
/// the main thread.
/// </summary>
internal sealed class ComingBack(ISyncSetup setup, SyncRequests requests, Serilog.ILogger logger)
{
    private int _started;
    private int _recreating;
    private bool _anyStartSeen;

    public void ScreenStarted()
    {
        if (_recreating > 0)
        {
            _recreating--;
            logger.Debug("A screen started again after Android recreated it, which isn't the user coming back");
            return;
        }

        var first = !_anyStartSeen;
        _anyStartSeen = true;
        if (++_started != 1 || first)
        {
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
    /// that follows replaces it and isn't counted.
    /// </summary>
    public void ScreenStopped(bool recreating)
    {
        if (recreating)
        {
            _recreating++;
            return;
        }

        if (_started > 0)
        {
            _started--;
        }
    }
}
