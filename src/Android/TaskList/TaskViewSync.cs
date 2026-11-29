using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>
/// Task View's sync: a pull of the list asks for a pass, and a line under the top app bar says why sync fails or can't
/// reach the host. Started and stopped with the activity; its members run on the UI thread.
/// </summary>
internal sealed class TaskViewSync(ISyncService sync, Action openSettings, ILogger logger)
{
    private SyncRequests? _requests;
    private Action<Action>? _post;
    private string _pullFailure = "";
    private ISyncStatus? _pullFailureStatus;

    /// <summary>Raised on the UI thread when what Task View shows for sync changed.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether a pass runs, whether this pull or something else asked for it.</summary>
    public bool Refreshing => _requests?.IsWorking ?? false;

    /// <summary>
    /// Why the last pull failed or why sync fails, then the last successful sync, or null when there's nothing to say.
    /// The sync status shows only once the phone is configured; a pull's own failure shows before.
    /// </summary>
    public string? StatusLine
    {
        get
        {
            var status = sync.Status;
            string reason;
            if (_pullFailure.Length > 0 && ReferenceEquals(status, _pullFailureStatus))
            {
                reason = _pullFailure;
            }
            else if (sync.Setup.State.IsConfigured && SyncStatusText.IsFailure(status))
            {
                reason = SyncStatusText.Details(status) ?? (status.State == SyncState.Offline ? "Can't reach the host." : "Sync failed.");
            }
            else
            {
                return null;
            }

            return reason + Environment.NewLine + SyncStatusText.LastSync(status);
        }
    }

    /// <summary>Starts listening to sync. <paramref name="post"/> runs an action on the UI thread, from any thread.</summary>
    public void Start(Action<Action> post)
    {
        Stop();
        _post = post;
        _requests = new SyncRequests(sync, post, RaiseChanged, logger);
        sync.Setup.Changed += OnSetupChanged;
    }

    public void Stop()
    {
        sync.Setup.Changed -= OnSetupChanged;
        _requests?.Dispose();
        _requests = null;
        _post = null;
    }

    /// <summary>Requests a pass, or does nothing while one runs. It never throws; a failure shows in <see cref="StatusLine"/>.</summary>
    public async Task PullAsync()
    {
        if (_requests is not { } requests)
        {
            return;
        }

        logger.Information("Task View pulled the list down to sync");
        _pullFailure = "";
        if (requests.IsWorking)
        {
            logger.Debug("Task View started no pass, since one is running");
        }

        await requests.SyncAsync();
        if (!ReferenceEquals(requests, _requests))
        {
            return;
        }

        _pullFailure = requests.FailureText;
        _pullFailureStatus = sync.Status;
        RaiseChanged();
    }

    /// <summary>Handles a tap on the status line.</summary>
    public void StatusTapped() => openSettings();

    private void OnSetupChanged(object? sender, EventArgs e) => _post?.Invoke(RaiseChanged);

    private void RaiseChanged()
    {
        if (_requests is not null)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
