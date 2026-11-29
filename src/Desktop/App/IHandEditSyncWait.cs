namespace Memoria.ToDo.Desktop.App;

/// <summary>The wait after hand edits to the data type files that ends in a sync request, as <see cref="CloneReloads"/> uses it.</summary>
internal interface IHandEditSyncWait
{
    /// <summary>Follows <paramref name="folder"/>, cancels any earlier wait, and returns the sink for this watch. A sink from an earlier call is ignored.</summary>
    IFolderChanges Watching(string folder);

    /// <summary>Cancels the wait and stops following the folder.</summary>
    void Stop();
}
