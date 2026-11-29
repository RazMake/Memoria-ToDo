using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Configure.Tests;

/// <summary>
/// The synced repository Configure's catch-up updates through. Its folder is the one Sync's setup has selected. Like the
/// real one it refuses an update for a folder that isn't selected, then runs the update; a test sees each update's
/// folder, and can run an action when one starts or make it fail.
/// </summary>
internal sealed class RecordingSyncedRepository(FakeSyncSetup setup) : ISyncedRepository
{
    /// <summary>The expected folder of each update asked for, in order.</summary>
    public List<string> Updates { get; } = [];

    /// <summary>Runs when an update starts, before its action.</summary>
    public Action? Updating { get; set; }

    /// <summary>When set, every update throws it instead of running its action.</summary>
    public Exception? UpdateFailure { get; set; }

    public string? Folder => setup.State.RepositoryFolder;

    public IReadOnlyList<ISkippedRepositoryFile> SkippedFiles => [];

    public event EventHandler? LocalSaved
    {
        add { }
        remove { }
    }

    public void Update(string expectedFolder, Action update)
    {
        Updates.Add(expectedFolder);
        if (expectedFolder != Folder)
        {
            throw new InvalidOperationException("The expected folder isn't selected.");
        }

        Updating?.Invoke();
        if (UpdateFailure is { } failure)
        {
            throw failure;
        }

        update();
    }
}
