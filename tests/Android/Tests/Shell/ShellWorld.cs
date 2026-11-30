using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Shared.Sync;
using Xunit;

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
/// Stands for Android's main thread, which Shell posts steps to. It runs a posted step at once until a test calls
/// <see cref="Queue"/>; then posted steps wait until <see cref="RunPosted"/>, so a test can put a screen start or stop before them.
/// </summary>
internal sealed class FakeMainThread
{
    private readonly object _gate = new();
    private readonly Queue<Action> _waiting = new();
    private TaskCompletionSource? _posted;
    private bool _queueing;

    /// <summary>The post Shell is connected with.</summary>
    public void Post(Action step)
    {
        lock (_gate)
        {
            if (_queueing)
            {
                _waiting.Enqueue(step);
                _posted?.TrySetResult();
                return;
            }
        }

        step();
    }

    /// <summary>From now on, posted steps wait until <see cref="RunPosted"/>.</summary>
    public void Queue()
    {
        lock (_gate) _queueing = true;
    }

    /// <summary>Completes when a step is waiting, which may be a worker thread's post.</summary>
    public Task Posted()
    {
        lock (_gate)
        {
            if (_waiting.Count > 0) return Task.CompletedTask;
            _posted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            return _posted.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
        }
    }

    /// <summary>Runs every waiting step, in the order posted.</summary>
    public void RunPosted()
    {
        while (true)
        {
            Action step;
            lock (_gate)
            {
                if (!_waiting.TryDequeue(out step!)) return;
            }

            step();
        }
    }
}

/// <summary>
/// The Shell under test, connected the way the composition root connects it, to counting screens, a fake Sync, a log
/// and a fake clock. Sync tells its first setup notice when its setup loads, as Connect asks it to, unless <c>holdSyncNotice</c> keeps it back.
/// </summary>
internal sealed class ShellWorld
{
    /// <summary>The device folder every world is connected with. Nothing is written to a real disk.</summary>
    public static readonly string DeviceFolder = Path.Combine(Path.GetTempPath(), "shell-tests", "device");

    /// <summary>The folder the fake installer downloads into, as the app's cache folder.</summary>
    public static readonly string CacheFolder = Path.Combine(Path.GetTempPath(), "shell-tests", "cache");

    /// <summary>The file in the device folder that keeps when updates were last checked.</summary>
    public static readonly string UpdateCheckTimeFile = Path.Combine(DeviceFolder, "last-update-check.txt");

    public CountingTaskViewScreen TaskView { get; } = new();
    public CountingAddScreen Add { get; } = new();
    public CountingConfigureScreen Configure { get; } = new();
    public FakeSyncService Sync { get; } = new();
    public InMemoryLogSink Log { get; } = new();
    public FakeTimeProvider Time { get; }
    public FakeWorkScheduler Scheduler { get; } = new();
    public FakePowerState Power { get; } = new();
    public FakeTopTasks TopTasks { get; } = new();
    public FakeFileSystem Files { get; }
    public FakeGitHub GitHub { get; } = new();
    public FakeApkInstaller Installer { get; }
    public FakeWidgetDrawer Drawer { get; } = new();

    /// <summary>The main thread Shell posts to. It runs steps at once until a test queues them.</summary>
    public FakeMainThread MainThread { get; } = new();

    /// <param name="installedVersion">The version of the app, as the composition root reads it from Android.</param>
    /// <param name="files">The device's files; pass the same ones to a second world to model a new process on the same phone.</param>
    /// <param name="time">The clock; pass the same one to a second world to model the same moment.</param>
    public ShellWorld(
        bool configured = true,
        bool holdSyncNotice = false,
        string installedVersion = "1.0.0",
        FakeFileSystem? files = null,
        FakeTimeProvider? time = null)
    {
        Time = time ?? new FakeTimeProvider();
        Files = files ?? new FakeFileSystem();
        Installer = new FakeApkInstaller(Files, CacheFolder);
        Sync.SetupControl.Publish(Sync.SetupControl.Snapshot with { IsConfigured = configured });
        Sync.HoldStartupPublication = holdSyncNotice;
        AppEntry.Connect(
            TaskView, Add, Configure, Sync, TopTasks, installedVersion, Files, DeviceFolder, Log.CreateLogger(),
            Time, Scheduler, Power, GitHub.CreateClient(), Installer, Drawer, MainThread.Post);
    }

    /// <summary>What the background worker runs, as the one this Shell's last Connect made.</summary>
    public BackgroundRun Background => BackgroundServices.Current.Get();

    /// <summary>What draws the widget, as the one this Shell's last Connect made. Android asks it to redraw through <see cref="HomeWidget.Redraw"/>.</summary>
    public HomeWidget Widget => WidgetServices.Current.Get();

    /// <summary>Completes when no update check or download is running. Call it after the screen starts or a banner is tapped.</summary>
    public Task UpdatesIdle() =>
        UpdateServices.Current.Get().Idle.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);

    /// <summary>Sync's status now says whether changes wait to be pushed.</summary>
    public void ChangesWait(bool waiting) => Sync.Publish(new FakeSyncStatus { HasPendingChanges = waiting });

    /// <summary>
    /// Opens the app, or from the app shortcut when <paramref name="action"/> is its action, or from the widget when it is one
    /// of the widget's, with <paramref name="taskId"/> for a task. Returns when the way in has opened its screen.
    /// </summary>
    public Task Open(string? action = null, string? taskId = null) => EntryServices.Current.Get().Open(action, taskId);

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
