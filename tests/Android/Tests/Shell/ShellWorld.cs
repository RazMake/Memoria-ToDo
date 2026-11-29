using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>Counts how often Configure was shown, and holds the phone settings Shell reads the swipe direction from.</summary>
internal sealed class CountingConfigureScreen : IConfigureScreen
{
    public FakePhoneSettings Settings { get; } = new();
    public IPhoneSettings PhoneSettings => Settings;
    public int Shown { get; private set; }

    public void Show() => Shown++;
}

/// <summary>Phone settings a test changes by hand.</summary>
internal sealed class FakePhoneSettings : IPhoneSettings
{
    public bool ResolveSwipesLeft { get; set; }
    public event EventHandler? Changed;
    public void Notify() => Changed?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// The Shell under test, connected the way the composition root connects it, to counting screens, a fake Sync, a log
/// and a fake clock. Sync tells its first setup notice when started, unless <c>holdSyncNotice</c> keeps it back.
/// </summary>
internal sealed class ShellWorld
{
    public CountingTaskViewScreen TaskView { get; } = new();
    public CountingAddScreen Add { get; } = new();
    public CountingConfigureScreen Configure { get; } = new();
    public FakeSyncService Sync { get; } = new();
    public InMemoryLogSink Log { get; } = new();
    public FakeTimeProvider Time { get; } = new();

    public ShellWorld(bool configured = true, bool holdSyncNotice = false)
    {
        Sync.SetupControl.Publish(Sync.SetupControl.Snapshot with { IsConfigured = configured });
        Sync.HoldStartupPublication = holdSyncNotice;
        AppEntry.Connect(TaskView, Add, Configure, Sync, Log.CreateLogger(), Time);
    }

    /// <summary>Opens the app, or from the app shortcut when <paramref name="action"/> is its action. Returns when the way in has opened its screen.</summary>
    public Task Open(string? action = null) => EntryServices.Current.Get().Open(action);

    /// <summary>Sync tells its listeners that setup changed, and whether the phone is now configured.</summary>
    public void SetupChanges(bool configured) =>
        Sync.SetupControl.Publish(Sync.SetupControl.Snapshot with { IsConfigured = configured });

    /// <summary>The class name Android reports for a screen that is neither the entry screen nor Configure.</summary>
    public const string TaskViewActivity = "memoria.todo.tasklist.TaskViewActivity";

    /// <summary>The class name Android reports for Configure's screen.</summary>
    public const string ConfigureActivity = "memoria.todo.configure.ConfigureActivity";

    /// <summary>The class name Android reports for Add's screen.</summary>
    public const string AddActivity = "memoria.todo.taskeditor.AddActivity";

    /// <summary>The class name Android reports for the entry screen.</summary>
    public static string EntryActivity => EntryActivityName.Value;

    /// <summary>Android started one of the app's screens, Task View's unless <paramref name="screen"/> says another.</summary>
    public void ScreenStarts(string screen = TaskViewActivity) => EntryServices.Current.Get().ScreenStarted(screen);

    /// <summary>
    /// Android stopped one of the app's screens, Task View's unless <paramref name="screen"/> says another.
    /// <paramref name="recreating"/> is whether Android stops it to recreate it, as after a rotation.
    /// </summary>
    public void ScreenStops(string screen = TaskViewActivity, bool recreating = false) =>
        EntryServices.Current.Get().ScreenStopped(screen, recreating);

    /// <summary>Android resumed one of the app's screens: it is in front, Task View's unless <paramref name="screen"/> says another.</summary>
    public void ScreenResumes(string screen = TaskViewActivity) => EntryServices.Current.Get().ScreenResumed(screen);

    /// <summary>Android paused one of the app's screens, which something else covers, such as the share sheet.</summary>
    public void ScreenPauses(string screen = TaskViewActivity) => EntryServices.Current.Get().ScreenPaused(screen);

    /// <summary>A screen comes to the front as Android does it: started, then resumed.</summary>
    public void ScreenComesToFront(string screen = TaskViewActivity)
    {
        ScreenStarts(screen);
        ScreenResumes(screen);
    }

    /// <summary>A screen leaves the front as Android does it: paused, then stopped.</summary>
    public void ScreenLeavesFront(string screen = TaskViewActivity, bool recreating = false)
    {
        ScreenPauses(screen);
        ScreenStops(screen, recreating);
    }
}
