using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Sync;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>
/// Asks Sync for a pass 30 seconds after the last hand edit to a data type file or the mention templates file in the watched clone.
/// The sink, Stop, Watching, and Dispose may run on any thread; the watch reports on thread-pool threads and the timer calls back
/// on another. One lock guards the state and is never held while calling Contacts' rules, Sync, or the logger.
/// </summary>
internal sealed class HandEditSyncWait : IHandEditSyncWait, IDisposable
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    private readonly ISyncService _sync;
    private readonly IContactFileRules _rules;
    private readonly ILogger _logger;
    private readonly QuietPeriod _quiet;    // used under _gate
    private readonly object _gate = new();

    private string? _folder;
    private Sink? _sink;
    private bool _disposed;
    private bool _waiting;          // whether a request is waiting
    private int _changes;           // the recognized changes since the last request
    private string? _firstPath;     // the first of them

    public HandEditSyncWait(ISyncService sync, IContactFileRules rules, TimeProvider time, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(rules);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(logger);
        _sync = sync;
        _rules = rules;
        _logger = logger;
        _quiet = new QuietPeriod(time, Wait, Request);
    }

    /// <inheritdoc />
    public IFolderChanges Watching(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
            throw new ArgumentException("Must be a folder path.", nameof(folder));

        Sink sink;
        bool cancelled;
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancelled = Cancel();
            _folder = folder;
            _sink = sink = new Sink(this);
        }

        _logger.Debug("Following {Folder} for hand edits to sync; an earlier wait was cancelled: {Cancelled}", folder, cancelled);
        return sink;
    }

    /// <inheritdoc />
    public void Stop()
    {
        bool cancelled;
        lock (_gate)
            cancelled = Cancel();
        _logger.Debug("Stopped following the clone for hand edits to sync; a wait was cancelled: {Cancelled}", cancelled);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            Cancel();
        }

        _quiet.Dispose();
    }

    /// <summary>Ignores the current watch's reports, forgets the folder, and cancels a waiting request. Returns whether one was waiting. Call under the lock.</summary>
    private bool Cancel()
    {
        var cancelled = _waiting;
        _sink = null;
        _folder = null;
        _waiting = false;
        _changes = 0;
        _firstPath = null;
        _quiet.Cancel();
        return cancelled;
    }

    /// <summary>Restarts the wait. Call under the lock, for the current sink.</summary>
    private void Restart()
    {
        _waiting = true;
        _quiet.Restart();
    }

    private void Request()
    {
        string? folder;
        int changes;
        string? firstPath;
        var left = TimeSpan.Zero;
        lock (_gate)
        {
            folder = _waiting ? _folder : null;
            (changes, firstPath) = (_changes, _firstPath);
            if (folder is not null)
            {
                if (!_quiet.WaitOutRest(out left))
                {
                    _waiting = false;
                    _changes = 0;
                    _firstPath = null;
                }
            }
        }

        if (folder is null)
        {
            _logger.Debug("A late timer found no sync request waiting");
            return;
        }

        if (left > TimeSpan.Zero)
        {
            _logger.Debug("An early timer call waits {Left} more for the clone {Folder}", left, folder);
            return;
        }

        try
        {
            _sync.RequestSync(folder);
            _logger.Information("Asked Sync to sync the clone {Folder} after hand edits: {Changes} recognized changes, the first {FirstPath}", folder, changes, firstPath);
        }
        catch (SyncNotReadyException e)
        {
            _logger.Warning(e, "Sync wasn't ready to sync the clone {Folder} after hand edits, so they wait for the next sync", folder);
        }
        catch (Exception e)
        {
            _logger.Error(e, "Asking Sync to sync the clone {Folder} after hand edits failed", folder);
        }
    }

    /// <summary>One watch's reports. Once the watch is replaced or stopped, they're ignored.</summary>
    private sealed class Sink(HandEditSyncWait owner) : IFolderChanges
    {
        public void Changed(string relativePath)
        {
            bool recognized;
            try
            {
                // Contacts' rules take "/" paths; the watcher reports "\".
                recognized = owner._rules.AffectsDataTypesOrTemplates(
                    relativePath.Contains('\\') ? relativePath.Replace('\\', '/') : relativePath);
            }
            catch (ArgumentException e)
            {
                owner._logger.Error(e, "Contacts rejected the changed path {Path}, so it starts no sync", relativePath);
                return;
            }

            if (!recognized)
                return;
            lock (owner._gate)
            {
                if (owner._sink != this)
                    return;
                if (owner._changes++ == 0)
                    owner._firstPath = relativePath;
                owner.Restart();
            }

            owner._logger.Debug("The change to {Path} restarted the wait for a sync request", relativePath);
        }

        public void Overflowed()
        {
            if (Restart())
                owner._logger.Debug("The watcher's buffer overflowed, so the wait for a sync request restarted");
        }

        public void Failed(Exception error)
        {
            if (Restart())
                owner._logger.Debug("The watch failed, so one final sync request is scheduled");
        }

        private bool Restart()
        {
            lock (owner._gate)
            {
                if (owner._sink != this)
                    return false;
                owner.Restart();
                return true;
            }
        }
    }
}
