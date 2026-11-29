using Memoria.ToDo.Shared.Sync;

namespace Memoria.ToDo.Desktop.Configure;

/// <summary>The three read-only lines about the repository: its address, the local folder, and the device's identity.</summary>
internal readonly record struct RepositoryLines(string Address, string Folder, string Identity);

/// <summary>The words the Sync settings show for the setup and the sync status.</summary>
internal static class SyncText
{
    /// <summary>The repository lines of the setup; a missing address or folder reads "None".</summary>
    public static RepositoryLines Repository(ISyncSetupState state) =>
        new(state.RepositoryAddress ?? "None", state.RepositoryFolder ?? "None", state.DeviceName);

    /// <summary>The status: the last success, pending changes, why the sync fails, and the skipped files, one per line.</summary>
    public static string Status(ISyncStatus status) =>
        SyncStatusText.Details(status) is { } details
            ? SyncStatusText.LastSync(status) + Environment.NewLine + details
            : SyncStatusText.LastSync(status);
}
