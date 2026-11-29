using System.Globalization;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The words both apps show for the sync status.</summary>
public static class SyncStatusText
{
    /// <summary>"Last successful sync: " and the time, in the current culture's short form, or "Not synced yet."</summary>
    public static string LastSync(ISyncStatus status) =>
        status.LastSuccessfulSync is { } at
            ? $"Last successful sync: {at.LocalDateTime.ToString("g", CultureInfo.CurrentCulture)}"
            : "Not synced yet.";

    /// <summary>
    /// One line each for waiting changes, the failure's details while sync fails, and each skipped file, or null when
    /// there are none.
    /// </summary>
    public static string? Details(ISyncStatus status)
    {
        var lines = new List<string>();
        if (status.HasPendingChanges)
        {
            lines.Add("Changes wait to be synced.");
        }

        if (IsFailure(status) && status.Details is not null)
        {
            lines.Add(status.Details);
        }

        lines.AddRange(status.SkippedFiles.Select(file => $"Skipped {file.RelativePath}: {file.Reason}"));
        return lines.Count == 0 ? null : string.Join(Environment.NewLine, lines);
    }

    /// <summary>Whether the sync failed, or can't reach the host.</summary>
    public static bool IsFailure(ISyncStatus status) => status.State is SyncState.Error or SyncState.Offline;
}
