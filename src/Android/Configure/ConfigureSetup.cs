using System.Globalization;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Android.Configure;

/// <summary>
/// The guided sync setup and the sync status Configure shows. Each step calls Sync's setup and Sync holds the result,
/// so what's shown is read from Sync; this keeps only the last message, whether Try again shows, and the old folder
/// waiting for a first sync. Operations never throw: a failure is logged and becomes <see cref="Message"/>.
/// Each page starts it when it starts and disposes the handle when it stops; its members run on the UI thread.
/// </summary>
internal sealed class ConfigureSetup(
    ISyncService sync, ISyncedRepository repository, ConfigureCarryIn carryIn, IFileSystem files, TimeProvider time, string clonesFolder, ILogger logger)
{
    private SyncRequests? _requests;
    private Action<Action>? _post;
    private Listening? _listening;
    private string? _oldFolder;

    /// <summary>Raised on the UI thread when something shown here changed.</summary>
    public event EventHandler? Changed;

    public string DeviceName => sync.Setup.State.DeviceName;

    /// <summary>The phone's public key in the form a git host takes, or null before Generate key.</summary>
    public string? PublicKey => sync.Setup.State.PublicKey;

    /// <summary>Why the last operation failed, or empty.</summary>
    public string Message { get; private set; } = "";

    /// <summary>The fingerprint of the host key Accept would trust, or null when there's none to accept.</summary>
    public string? HostKeyFingerprint => sync.Setup.State.HostKey is { CanAccept: true } key ? key.Fingerprint : null;

    /// <summary>Whether a first sync failed, so Try again runs it again.</summary>
    public bool TryAgainVisible { get; private set; }

    /// <summary>Whether an operation runs, so the screen can show it and refuse another.</summary>
    public bool Busy { get; private set; }

    /// <summary>Whether the sync status shows: only once the phone is configured.</summary>
    public bool StatusVisible => sync.Setup.State.IsConfigured;

    public string LastSync => SyncStatusText.LastSync(sync.Status);

    public string? Details => SyncStatusText.Details(sync.Status);

    /// <summary>The repository's address Sync holds, or null when there is none.</summary>
    public string? RepositoryAddress => sync.Setup.State.RepositoryAddress;

    /// <summary>The setup snapshot Sync holds, for the opening rule.</summary>
    public ISyncSetupState State => sync.Setup.State;

    /// <summary>The status Sync holds, for the opening rule.</summary>
    public ISyncStatus Status => sync.Status;

    /// <summary>
    /// Starts listening to sync, in place of any earlier Start. <paramref name="post"/> runs an action on the UI thread,
    /// from any thread. Disposing the returned handle stops listening, unless a later Start replaced it: Android starts
    /// the next page before it stops the one behind, and the page behind must not stop the page in front.
    /// </summary>
    public IDisposable Start(Action<Action> post)
    {
        StopListening();
        _post = post;
        _requests = new SyncRequests(sync, post, RaiseChanged, logger);
        sync.Setup.Changed += OnSetupChanged;
        _listening = new Listening(this);
        return _listening;
    }

    private sealed class Listening(ConfigureSetup setup) : IDisposable
    {
        public void Dispose()
        {
            if (ReferenceEquals(setup._listening, this))
            {
                setup.StopListening();
            }
        }
    }

    private void StopListening()
    {
        sync.Setup.Changed -= OnSetupChanged;
        _requests?.Dispose();
        _requests = null;
        _post = null;
        _listening = null;
    }

    /// <summary>Logs a failure of a step the activity ran itself, such as Share, and shows it.</summary>
    public void ShowFailure(string what, Exception failure)
    {
        logger.Error(failure, "Configure couldn't {Operation}", what);
        Message = failure.Message;
        RaiseChanged();
    }

    /// <summary>The host's page for adding the phone's key when Sync knows one for <paramref name="address"/>, or null.</summary>
    public Uri? AddKeyPage(string address) =>
        sync.Setup.CheckAddress(address.Trim(), out var page) ? page : null;

    public Task SetDeviceNameAsync(string name) =>
        ExclusiveAsync(async () =>
        {
            if (await RunAsync("save the device name", () => sync.Setup.SetDeviceNameAsync(name, CancellationToken.None)))
            {
                logger.Information("Configure saved the device name {Name}", name);
            }
        });

    public Task GenerateKeyAsync() =>
        ExclusiveAsync(async () =>
        {
            if (await RunAsync("make the key", () => sync.Setup.GenerateKeyAsync(CancellationToken.None)))
            {
                logger.Information("Configure made this phone's key");
            }
        });

    public Task AcceptHostKeyAsync() =>
        ExclusiveAsync(async () =>
        {
            if (HostKeyFingerprint is not { } fingerprint)
            {
                logger.Debug("Configure accepted no host key, since none is offered to accept");
                return;
            }

            if (await RunAsync("accept the host key", () => sync.Setup.AcceptHostKeyAsync(fingerprint, CancellationToken.None)))
            {
                logger.Information("Configure accepted the host key {Fingerprint}", fingerprint);
            }
        });

    /// <summary>Clones the repository into a new folder with the phone's tasks carried in, then runs the first sync.</summary>
    public Task SetUpAsync(string address) =>
        ExclusiveAsync(async () =>
        {
            address = address.Trim();
            TryAgainVisible = false;
            if (!sync.Setup.CheckAddress(address, out _))
            {
                logger.Debug("Configure refused the address {Address}, which Sync doesn't accept", address);
                Message = "Enter the repository's SSH address, such as " + RepositoryAddressExample.Value + ".";
                return;
            }

            var previous = sync.Setup.State.RepositoryFolder;
            var folder = Path.Combine(clonesFolder, "clone-" + time.GetUtcNow().UtcDateTime.ToString("yyyyMMdd'T'HHmmssfff'Z'", CultureInfo.InvariantCulture));
            if (!await RunAsync("set up sync", () => sync.Setup.CloneAsync(address, folder, (clone, token) => Prepare(previous, clone, token), CancellationToken.None)))
            {
                return;
            }

            logger.Information("Configure cloned {Address} into {Folder}", address, folder);
            _oldFolder = previous;
            await FirstSyncAsync();
        });

    /// <summary>Runs the first sync again after it failed. The clone stays selected, so setup isn't repeated.</summary>
    public Task TryAgainAsync() =>
        ExclusiveAsync(() =>
        {
            TryAgainVisible = false;
            return FirstSyncAsync();
        });

    public Task SyncNowAsync() =>
        ExclusiveAsync(async () =>
        {
            if (_requests is not { } requests)
            {
                logger.Debug("Configure ran no sync, since the screen isn't started");
                return;
            }

            await requests.SyncAsync();
            if (ReferenceEquals(requests, _requests))
            {
                Message = requests.FailureText;
            }
        });

    // Copies the old folder's tasks into the new clone before Sync selects it, and removes the new clone when that fails or is cancelled.
    private Task Prepare(string? previous, string clone, CancellationToken cancellationToken)
    {
        if (previous is null)
        {
            logger.Debug("Configure carried nothing into {Folder}, since no folder was selected", clone);
            return Task.CompletedTask;
        }

        try
        {
            var carried = carryIn.Run(previous, clone, cancellationToken);
            logger.Information("Configure carried {Count} tasks from {Old} into the new clone {Folder}", carried, previous, clone);
            return Task.CompletedTask;
        }
        catch (Exception)
        {
            DeleteFolder(clone, "the new clone");
            throw;
        }
    }

    private async Task FirstSyncAsync()
    {
        if (_requests is not { } requests || requests.IsWorking)
        {
            logger.Debug("Configure waits to confirm the first sync, since it is not started or a pass already runs");
            TryAgainVisible = true;
            Message = "Sync is already running. Try again when it ends.";
            return;
        }

        await requests.SyncAsync();
        if (!ReferenceEquals(requests, _requests))
        {
            logger.Debug("Configure can't confirm the first sync, since the screen stopped while it ran");
            TryAgainVisible = true;
            return;
        }

        if (requests.FailureText.Length > 0)
        {
            Message = requests.FailureText;
            TryAgainVisible = true;
            return;
        }

        if (_oldFolder is { } old)
        {
            if (old != sync.Setup.State.RepositoryFolder && sync.Setup.State.RepositoryFolder is { } clone)
            {
                if (!await CatchUpAsync(old, clone))
                {
                    TryAgainVisible = true;
                    return;
                }

                await Task.Run(() => DeleteFolder(old, "the old clone"));
            }

            carryIn.Forget();
            _oldFolder = null;
        }
    }

    // Carries the old folder in once more, under the repository's lock, so a task saved there after the first copy isn't deleted with it.
    private async Task<bool> CatchUpAsync(string old, string clone)
    {
        try
        {
            var carried = await Task.Run(() =>
            {
                var count = 0;
                repository.Update(clone, () => count = carryIn.CatchUp(old, clone, CancellationToken.None));
                return count;
            });
            logger.Information("Configure caught up {Count} tasks from {Old} into {Folder} before deleting it", carried, old, clone);
            return true;
        }
        catch (Exception failure)
        {
            logger.Debug("Configure keeps the old folder {Old}, since the catch-up into {Folder} failed", old, clone);
            ShowFailure("carry the latest tasks into the new clone", failure);
            return false;
        }
    }

    private void DeleteFolder(string folder, string what)
    {
        try
        {
            files.DeleteFolder(folder);
            logger.Information("Configure deleted {What} {Folder}", what, folder);
        }
        catch (Exception failure)
        {
            logger.Warning(failure, "Configure couldn't delete {What} {Folder}, which only takes space", what, folder);
        }
    }

    private async Task<bool> RunAsync(string what, Func<Task> operation)
    {
        try
        {
            await operation();
            return true;
        }
        catch (OperationCanceledException)
        {
            logger.Information("Configure's operation to {Operation} was cancelled", what);
            Message = "Cancelled.";
            return false;
        }
        catch (Exception failure)
        {
            ShowFailure(what, failure);
            return false;
        }
    }

    private async Task ExclusiveAsync(Func<Task> operation)
    {
        if (Busy)
        {
            logger.Debug("Configure ignored a request, since an operation runs");
            return;
        }

        Busy = true;
        Message = "";
        RaiseChanged();
        try
        {
            await operation();
        }
        finally
        {
            Busy = false;
            RaiseChanged();
        }
    }

    private void OnSetupChanged(object? sender, EventArgs e) => _post?.Invoke(RaiseChanged);

    private void RaiseChanged()
    {
        if (_requests is not null)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }
}
