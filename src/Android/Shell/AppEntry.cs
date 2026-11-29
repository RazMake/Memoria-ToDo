using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Android.Configure;

namespace Memoria.ToDo.Android.Shell;

/// <summary>The ways into the app. See docs/architecture/android/shell.md, "Public interface".</summary>
public static class AppEntry
{
    public static void Connect(ITaskViewScreen taskView, IAddScreen add, IPhoneSettings phoneSettings, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(phoneSettings);
        Connect(taskView, add, logger);
        void Apply(object? sender, EventArgs args)
        {
            taskView.ResolveSwipesLeft = phoneSettings.ResolveSwipesLeft;
            logger.Debug("Shell applied swipe left to resolve: {Resolves}", taskView.ResolveSwipesLeft);
        }

        Apply(null, EventArgs.Empty);
        phoneSettings.Changed += Apply;
    }

    /// <summary>
    /// Connects opening the app to Task View, and the app shortcut to Add. The composition root calls it once, last,
    /// before Android opens any screen. Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static void Connect(ITaskViewScreen taskView, IAddScreen add, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(taskView);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(logger);
        EntryServices.Current.Set(new AppOpening(taskView, add, logger));
    }
}
