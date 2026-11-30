using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Shared.Fakes;

public sealed class FakeSyncService : ISyncService
{
    public ISyncStatus Status { get; private set; } = new FakeSyncStatus();
    public FakeSyncSetup SetupControl { get; } = new();
    public ISyncSetup Setup => SetupControl;
    private EventHandler? statusChanged;
    public event EventHandler? StatusChanged
    {
        add { statusChanged += value; StatusSubscriberCount++; }
        remove { statusChanged -= value; StatusSubscriberCount--; }
    }
    public int StatusSubscriberCount { get; private set; }
    public int StartCount { get; private set; }
    public int LoadSetupCount { get; private set; }
    private bool published;
    public int SyncCount { get; private set; }
    public int StopCount { get; private set; }
    public int DisposeCount { get; private set; }
    public bool HoldStartupPublication { get; set; }
    public Func<CancellationToken, Task<ISyncStatus>>? SyncOperation { get; set; }

    /// <summary>When set, <see cref="SyncNowAsync"/> returns a task that fails with it, as Sync's does when it can't start a pass.</summary>
    public SyncNotReadyException? NotReady { get; set; }
    public Func<CancellationToken, Task>? StopOperation { get; set; }

    private readonly List<string> requestedFolders = [];

    /// <summary>The expected folder of every <see cref="RequestSync"/> call, in order, including calls that threw.</summary>
    public IReadOnlyList<string> RequestedFolders
    {
        get { lock (requestedFolders) { return [.. requestedFolders]; } }
    }

    /// <summary>When set, <see cref="RequestSync"/> throws it after recording the call, as Sync does when it is not ready.</summary>
    public Exception? RequestSyncFailure { get; set; }

    /// <inheritdoc />
    public void RequestSync(string expectedFolder)
    {
        lock (requestedFolders) { requestedFolders.Add(expectedFolder); }
        if (RequestSyncFailure is { } failure)
            throw failure;
    }

    public void Publish(ISyncStatus status)
    {
        Status = status;
        statusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Counts the call, and publishes the first setup notice unless <see cref="HoldStartupPublication"/> keeps it back.</summary>
    public void LoadSetup()
    {
        LoadSetupCount++;
        PublishFirstNotice();
    }

    /// <summary>Counts the call, and publishes the first setup notice unless <see cref="HoldStartupPublication"/> keeps it back or <see cref="LoadSetup"/> already did.</summary>
    public void Start()
    {
        StartCount++;
        PublishFirstNotice();
    }

    private void PublishFirstNotice()
    {
        if (published || HoldStartupPublication)
            return;
        published = true;
        SetupControl.Publish(SetupControl.Snapshot);
    }

    public Task<ISyncStatus> SyncNowAsync(CancellationToken cancellationToken)
    {
        SyncCount++;
        return (NotReady is { } notReady
            ? Task.FromException<ISyncStatus>(notReady)
            : SyncOperation?.Invoke(cancellationToken) ?? Task.FromResult(Status)).WaitAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        StopCount++;
        return StopOperation?.Invoke(cancellationToken) ?? Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        DisposeCount++;
        return ValueTask.CompletedTask;
    }
}
