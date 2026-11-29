using Memoria.ToDo.Android.TaskEditor;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What opening the app does. The entry activity calls it, then closes.</summary>
internal sealed class AppOpening(IAddScreen add, IAppHome home, ComingBack? comingBack, IScreenWatcher? watcher, Serilog.ILogger logger)
{
    /// <summary>
    /// Opens Add at once when <paramref name="action"/> is the app shortcut's, and where opening the app leads for any
    /// other, or none. Completes when the screen is open, which is at once unless the app waits to learn where it leads.
    /// </summary>
    public Task Open(string? action)
    {
        watcher?.Opening();
        if (action == AddActionName.Value)
        {
            logger.Information("Opening the app from the app shortcut");
            logger.Debug("The app shortcut leads to Add");
            add.Show();
            return Task.CompletedTask;
        }

        logger.Information("Opening the app");
        logger.Debug("Opening the app, for the action {Action}", action);
        return home.OpenAsync();
    }

    /// <summary>Android started one of the app's screens, named by its class name.</summary>
    internal void ScreenStarted(string screen) => comingBack?.ScreenStarted();

    /// <summary>
    /// Android stopped one of the app's screens. <paramref name="recreating"/> is whether it stops it only to recreate it,
    /// as after a rotation, which isn't the user leaving.
    /// </summary>
    internal void ScreenStopped(string screen, bool recreating) => comingBack?.ScreenStopped(recreating);

    /// <summary>Android resumed one of the app's screens, named by its class name: it's in front.</summary>
    internal void ScreenResumed(string screen) => watcher?.ScreenResumed(screen);

    /// <summary>Android paused one of the app's screens, named by its class name: it's no longer in front.</summary>
    internal void ScreenPaused(string screen) => watcher?.ScreenPaused(screen);
}
