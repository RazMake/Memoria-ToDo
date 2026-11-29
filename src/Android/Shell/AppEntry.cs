using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>The ways into the app. See docs/architecture/android/shell.md, "Public interface".</summary>
public static partial class AppEntry
{
    public static void Connect(ITaskViewScreen taskView, IAddScreen add, IPhoneSettings phoneSettings, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(phoneSettings);
        Connect(taskView, add, logger);
        FollowSwipeDirection(taskView, phoneSettings, logger);
    }

    /// <summary>
    /// Connects opening the app to Task View when the phone is configured and to Configure until then, the app shortcut
    /// to Add, and Task View's swipe direction to Configure's phone settings. Starts sync, and asks it for a pass when
    /// the user comes back to the app once the phone is configured. The composition root calls it once, last, before
    /// Android opens any screen. Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static void Connect(
        ITaskViewScreen taskView, IAddScreen add, IConfigureScreen configure, ISyncService sync, Serilog.ILogger logger) =>
        Connect(taskView, add, configure, sync, logger, TimeProvider.System);

    internal static void Connect(
        ITaskViewScreen taskView,
        IAddScreen add,
        IConfigureScreen configure,
        ISyncService sync,
        Serilog.ILogger logger,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(taskView);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(time);
        FollowSwipeDirection(taskView, configure.PhoneSettings, logger);

        // The passes this asks for are never stopped by Shell, and the requests live as long as the app.
        var requests = new SyncRequests(sync, post: action => action(), changed: () => { }, logger);
        var home = new ConfiguredHome(sync.Setup, taskView, configure, logger, time);
        var comingBack = new ComingBack(sync.Setup, requests, logger);
        EntryServices.Current.Set(new AppOpening(add, home, comingBack, home, logger));
        WatchScreens();
        sync.Start();
    }

    // Watches the app's screens from here on, not from the entry screen, which a process restored into another screen never runs.
    // Android-only, so it's implemented in AppEntry.Android.cs; elsewhere nothing reports a screen.
    static partial void WatchScreens();

    private static void FollowSwipeDirection(ITaskViewScreen taskView, IPhoneSettings phoneSettings, Serilog.ILogger logger)
    {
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
        EntryServices.Current.Set(new AppOpening(add, new TaskViewHome(taskView, logger), comingBack: null, watcher: null, logger));
    }
}
