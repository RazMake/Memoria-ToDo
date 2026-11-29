namespace Memoria.ToDo.Shared.Sync;

/// <summary>Most tests clone with no preparation step; they call this instead of passing a null one each time.</summary>
public static class SyncSetupWithoutPreparation
{
    public static Task CloneAsync(this ISyncSetup setup, string address, string folder, CancellationToken cancellationToken) =>
        setup.CloneAsync(address, folder, null, cancellationToken);
}
