using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Records this app's clone in repositories.json at start and whenever Sync's setup changes; it lives as long as the setup.</summary>
internal sealed class RepositoriesRecorder
{
    private readonly ISyncSetup _setup;
    private readonly RepositoriesFile _repositories;

    public RepositoriesRecorder(ISyncSetup setup, RepositoriesFile repositories)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(repositories);
        _setup = setup;
        _repositories = repositories;
        // Changed may come from any thread; RepositoriesFile serializes its writes.
        setup.Changed += (_, _) => RecordCurrent();
        RecordCurrent();
    }

    private void RecordCurrent()
    {
        var state = _setup.State;
        if (state is { IsConfigured: true, RepositoryFolder: { } folder, RepositoryAddress: { } address })
        {
            _repositories.Record(folder, address);
        }
    }
}
