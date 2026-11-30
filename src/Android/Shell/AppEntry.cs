using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Shared.Platform;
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
    /// and the widget's taps to Add and Task View, and Task View's swipe direction to Configure's phone settings. Loads
    /// the setup, starts sync when the process's first screen starts, asks it for a pass when the user comes back to the app once the phone is configured, schedules the periodic
    /// background sync, and schedules the push when the user leaves with changes waiting. Checks for updates when a
    /// screen starts, comparing with <paramref name="installedVersion"/> and keeping the last check's time in a file in
    /// <paramref name="deviceFolder"/>, and draws the home-screen widget from <paramref name="topTasks"/>. The composition
    /// root calls it once, last, before Android opens any screen. Throws <see cref="ArgumentNullException"/> when an argument
    /// is null, and <see cref="ArgumentException"/> when <paramref name="installedVersion"/> isn't three whole numbers or
    /// <paramref name="deviceFolder"/> isn't a full path.
    /// </summary>
    public static void Connect(
        ITaskViewScreen taskView,
        IAddScreen add,
        IConfigureScreen configure,
        ISyncService sync,
        ITopTasks topTasks,
        string installedVersion,
        IFileSystem files,
        string deviceFolder,
        Serilog.ILogger logger)
    {
        // Validated here too, since the client is made from the version before the overload below can validate it.
        ParseInstalledVersion(installedVersion);

        // On Android WorkManager, PowerManager, the installer, and the widget stand in; elsewhere nothing runs in the background.
        IWorkScheduler scheduler = NoBackground.Instance;
        IPowerState power = NoBackground.Instance;
        IApkInstaller installer = NotOnAndroid.Instance;
        IWidgetDrawer drawer = NotOnAndroid.Instance;
        UseAndroidBackground(ref scheduler, ref power);
        UseAndroidInstallerAndWidget(ref installer, ref drawer);
        Action<Action> post = action => action();
        UseAndroidMainThread(ref post);
        Connect(
            taskView, add, configure, sync, topTasks, installedVersion, files, deviceFolder, logger,
            TimeProvider.System, scheduler, power, GitHubClient.Create(installedVersion), installer, drawer, post);
    }

    internal static void Connect(
        ITaskViewScreen taskView,
        IAddScreen add,
        IConfigureScreen configure,
        ISyncService sync,
        ITopTasks topTasks,
        string installedVersion,
        IFileSystem files,
        string deviceFolder,
        Serilog.ILogger logger,
        TimeProvider time,
        IWorkScheduler scheduler,
        IPowerState power,
        HttpClient github,
        IApkInstaller installer,
        IWidgetDrawer drawer,
        Action<Action> post)
    {
        ArgumentNullException.ThrowIfNull(taskView);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(topTasks);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(deviceFolder);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(scheduler);
        ArgumentNullException.ThrowIfNull(power);
        ArgumentNullException.ThrowIfNull(github);
        ArgumentNullException.ThrowIfNull(installer);
        ArgumentNullException.ThrowIfNull(drawer);
        ArgumentNullException.ThrowIfNull(post);
        var installed = ParseInstalledVersion(installedVersion);
        if (!Path.IsPathFullyQualified(deviceFolder)) throw new ArgumentException($"The device folder isn't a full path: {deviceFolder}", nameof(deviceFolder));
        FollowSwipeDirection(taskView, configure.PhoneSettings, logger);

        // The passes this asks for are never stopped by Shell, and the requests live as long as the app.
        var requests = new SyncRequests(sync, post: action => action(), changed: () => { }, logger);
        var notice = new FirstSetupNotice(sync.Setup, time);
        var home = new ConfiguredHome(sync.Setup, taskView, configure, logger, notice);
        var work = new LoggingWorkScheduler(scheduler, logger);
        var screens = new StartedScreens();
        var comingBack = new ComingBack(screens, sync.Start, sync.Setup, requests, () => sync.Status.HasPendingChanges, work, logger);
        var updates = UpdateCheck.Create(taskView, github, installer, files, deviceFolder,         installed, time, screens, logger, post);
        UpdateServices.Current.Set(updates);
        WidgetServices.Current.Set(new HomeWidget(topTasks, sync.Setup, drawer, logger));
        EntryServices.Current.Set(new AppOpening(add, taskView, home, comingBack, home, updates, logger));
        BackgroundServices.Current.Set(new BackgroundRun(sync, power, notice, logger));
        WatchScreens();
        work.Schedule(BackgroundWork.PeriodicSync);
        sync.LoadSetup();
    }

    private static ReleaseVersion ParseInstalledVersion(string installedVersion) =>
        ReleaseVersion.Parse(installedVersion)
        ?? throw new ArgumentException($"The installed version isn't three whole numbers: {installedVersion}", nameof(installedVersion));

    // Watches the app's screens from here on, not from the entry screen, which a process restored into another screen never runs.
    // Android-only, so it's implemented in AppEntry.Android.cs; elsewhere nothing reports a screen.
    static partial void WatchScreens();

    // Replaces the no-op scheduler and power state with WorkManager's and PowerManager's. Android-only, so it's implemented
    // in AppEntry.Android.cs; elsewhere both stay as they are.
    static partial void UseAndroidBackground(ref IWorkScheduler scheduler, ref IPowerState power);

    // Replaces the stand-ins for the installer and the widget with Android's. Android-only, so it's implemented in
    // AppEntry.Android.cs; elsewhere both stay as they are.
    static partial void UseAndroidInstallerAndWidget(ref IApkInstaller installer, ref IWidgetDrawer drawer);

    // Replaces the post that runs a step at once with one that runs it on Android's main thread, where screen starts and stops
    // are reported. Android-only, so it's implemented in AppEntry.Android.cs; elsewhere it stays as it is.
    static partial void UseAndroidMainThread(ref Action<Action> post);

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
        EntryServices.Current.Set(new AppOpening(add, taskView, new TaskViewHome(taskView, logger), comingBack: null, watcher: null, updates: null, logger));
    }
}
