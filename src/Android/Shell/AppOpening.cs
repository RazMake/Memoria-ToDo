using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What opening the app does. The entry activity calls it, then closes.</summary>
internal sealed class AppOpening(
    IAddScreen add,
    ITaskViewScreen taskView,
    IAppHome home,
    ComingBack? comingBack,
    IScreenWatcher? watcher,
    UpdateCheck? updates,
    Serilog.ILogger logger)
{
    /// <summary>
    /// Opens Add at once when <paramref name="action"/> is the app shortcut's or the widget's Add button's, Task View with
    /// <paramref name="taskId"/> expanded at once when it's the widget's task tap, and where opening the app leads for any
    /// other, or none. Completes when the screen is open, which is at once unless the app waits to learn where it leads.
    /// Throws <see cref="ArgumentException"/>, opening nothing, when a task tap has no task ID.
    /// </summary>
    public Task Open(string? action, string? taskId = null)
    {
        if (action == WidgetActionName.OpenTask) ArgumentException.ThrowIfNullOrEmpty(taskId);
        watcher?.Opening();
        if (action == AddActionName.Value)
        {
            logger.Information("Opening the app from the app shortcut");
            logger.Debug("The app shortcut leads to Add");
            add.Show();
            return Task.CompletedTask;
        }

        if (action == WidgetActionName.Add)
        {
            logger.Information("Opening the app from the widget's Add button");
            logger.Debug("The widget's Add button leads to Add");
            add.Show();
            return Task.CompletedTask;
        }

        if (action == WidgetActionName.OpenTask)
        {
            logger.Information("Opening the app from a task in the widget");
            logger.Debug("The widget's task {TaskId} leads to Task View", taskId);
            taskView.Show(taskId!);
            return Task.CompletedTask;
        }

        logger.Information("Opening the app");
        logger.Debug("Opening the app, for the action {Action}", action);
        return home.OpenAsync();
    }

    /// <summary>Android started one of the app's screens, named by its class name.</summary>
    internal void ScreenStarted(string screen)
    {
        comingBack?.ScreenStarted();
        updates?.ScreenStarted();
    }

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
