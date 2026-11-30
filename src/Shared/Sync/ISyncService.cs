namespace Memoria.ToDo.Shared.Sync;

/// <summary>One device's serialized synchronization service. Getters return cached snapshots without I/O.</summary>
public interface ISyncService : IAsyncDisposable
{
    ISyncStatus Status { get; }
    ISyncSetup Setup { get; }

    /// <summary>Raised after a status change, outside the repository's lock, on any thread.</summary>
    event EventHandler? StatusChanged;

    /// <summary>
    /// Loads and publishes the setup on the owned worker, without starting automatic triggers or a pass, and returns
    /// without waiting for I/O. Repeated calls, and calls after Start, do nothing. A later Start doesn't load again, and
    /// still starts the triggers and requests the initial sync once the load ends. Throws ObjectDisposedException after stopping.
    /// </summary>
    void LoadSetup();

    /// <summary>
    /// Loads and publishes the setup as LoadSetup does, unless it already has, then starts automatic triggers and requests
    /// the initial sync, without waiting for I/O. Repeated calls do nothing. Throws ObjectDisposedException after stopping.
    /// </summary>
    void Start();

    /// <summary>
    /// Starts a pass or joins the active pass, also before Start. Operational failures are returned
    /// as a failed status. Cancellation stops only this caller's wait, not the service-owned pass.
    /// Throws SyncNotReadyException before starting a pass when no repository or device key is available,
    /// or the selected repository contains the device-only data folder.
    /// </summary>
    /// <exception cref="ObjectDisposedException">
    /// The service has stopped or been disposed, including when a queued request reaches a stopped service.
    /// </exception>
    Task<ISyncStatus> SyncNowAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Requests a fresh automatic pass for the expected selected clone, without the local-save delay.
    /// Coalesces requests; if a pass is active, queues a follow-up that reads changes after this request.
    /// Invalid arguments fail before scheduling. Obsolete-folder requests are discarded with a Debug log,
    /// both before scheduling and before dispatch. Throws SyncNotReadyException for the existing not-ready cases.
    /// After the service stops, does nothing and returns, like every automatic trigger.
    /// </summary>
    void RequestSync(string expectedFolder);

    /// <summary>
    /// Permanently stops triggers, cancels owned work, and awaits the worker and transport cleanup.
    /// Repeated calls join the same shutdown. Cancellation stops only this caller's wait.
    /// DisposeAsync joins shutdown without caller cancellation; neither operation blocks a UI thread.
    /// </summary>
    Task StopAsync(CancellationToken cancellationToken);
}
