using Memoria.ToDo.Android.Configure;
using Memoria.ToDo.Android.TaskList;
using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Opening the app leads to Task View once the phone is configured, and to Configure until then. The first open waits
/// up to 5 seconds for Sync's first setup notice; later opens read what the last notice said. When setup finishes
/// while the Configure Shell sent the user to is in front, or hasn't started yet, it opens Task View; when that screen
/// isn't in front, it waits and opens Task View once, when that screen next comes to the front. Opening the app again
/// drops the waiting handoff.
/// </summary>
internal sealed class ConfiguredHome : IAppHome, IScreenWatcher
{
    private static readonly TimeSpan NoticeWait = TimeSpan.FromSeconds(5);

    private readonly ISyncSetup _setup;
    private readonly ITaskViewScreen _taskView;
    private readonly IConfigureScreen _configure;
    private readonly Serilog.ILogger _logger;
    private readonly TimeProvider _time;
    private readonly TaskCompletionSource _told = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly object _gate = new();

    // The handoff to Task View when setup finishes: _pending from when Shell opens Configure until its screen resumes,
    // then _sent names that screen, and _waiting says setup finished while it wasn't in front. A screen is in front while
    // Android has it resumed. All guarded by _gate.
    private bool _pending;
    private string? _sent;
    private bool _waiting;
    private string? _front;

    /// <summary>Starts listening to <paramref name="setup"/> at once, so the first notice is never missed.</summary>
    public ConfiguredHome(
        ISyncSetup setup, ITaskViewScreen taskView, IConfigureScreen configure, Serilog.ILogger logger, TimeProvider time)
    {
        _setup = setup;
        _taskView = taskView;
        _configure = configure;
        _logger = logger;
        _time = time;
        _setup.Changed += OnSetupChanged;
    }

    public async Task OpenAsync()
    {
        if (!_told.Task.IsCompleted)
        {
            try
            {
                await _told.Task.WaitAsync(NoticeWait, _time);
            }
            catch (TimeoutException)
            {
                _logger.Warning("Sync didn't say whether the phone is configured within {Seconds} seconds", NoticeWait.TotalSeconds);
                _logger.Debug("Opening the app leads to Configure, since no setup notice came in time");
                OpenConfigure();
                return;
            }
        }

        if (_setup.State.IsConfigured)
        {
            _logger.Debug("Opening the app leads to Task View, since the phone is configured");
            _taskView.Show();
            return;
        }

        _logger.Debug("Opening the app leads to Configure, since the phone isn't configured");
        OpenConfigure();
    }

    private void OpenConfigure()
    {
        lock (_gate)
        {
            _pending = true;
            _sent = null;
            _waiting = false;
        }

        _configure.Show();
    }

    public void Opening()
    {
        lock (_gate)
        {
            if (_pending || _sent is not null)
            {
                _logger.Debug("Opening the app again drops the handoff to Task View that waited for setup to finish");
            }

            _pending = false;
            _sent = null;
            _waiting = false;
        }
    }

    public void ScreenResumed(string screen)
    {
        if (screen == EntryActivityName.Value)
        {
            return;
        }

        var handOff = false;
        lock (_gate)
        {
            _front = screen;
            if (_pending)
            {
                _pending = false;
                _sent = screen;
                _logger.Debug("The screen {Screen} is the Configure Shell sent the user to", screen);
            }
            else if (_waiting && screen == _sent)
            {
                _waiting = false;
                _sent = null;
                handOff = true;
            }
        }

        if (handOff)
        {
            _logger.Debug("The Configure Shell sent the user to is back in front after setup finished, so Task View opens");
            _taskView.Show();
        }
    }

    public void ScreenPaused(string screen)
    {
        lock (_gate)
        {
            if (_front == screen)
            {
                _front = null;
            }
        }
    }

    private void OnSetupChanged(object? sender, EventArgs args)
    {
        _told.TrySetResult();
        if (!_setup.State.IsConfigured)
        {
            return;
        }

        var handOff = false;
        lock (_gate)
        {
            if (_pending || (_sent is not null && _sent == _front))
            {
                _pending = false;
                _sent = null;
                handOff = true;
            }
            else if (_sent is not null && !_waiting)
            {
                _waiting = true;
                _logger.Debug("Setup finished while the Configure Shell sent the user to isn't in front, so Task View waits for it to come back");
            }
        }

        if (handOff)
        {
            _logger.Debug("Setup finished in the Configure Shell opened, so Task View opens");
            _taskView.Show();
        }
    }
}
