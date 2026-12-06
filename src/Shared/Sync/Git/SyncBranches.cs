namespace Memoria.ToDo.Shared.Sync;

/// <summary>The branch names Sync uses. Both are fixed, not settings (docs/architecture/sync.md).</summary>
internal static class SyncBranches
{
    /// <summary>The branch this app syncs.</summary>
    public const string AppBranch = "memoria-todo";

    /// <summary>The branch the Obsidian plugin syncs.</summary>
    public const string SiblingBranch = "memoria-obsidian";

    /// <summary>
    /// The old branch: the remote's default branch, where an app version that predates <see cref="AppBranch"/> still syncs.
    /// Null when the remote has no default, or its default is one of the two app branches.
    /// </summary>
    public static string? OldBranchOf(string? remoteDefaultBranch) =>
        remoteDefaultBranch is null or AppBranch or SiblingBranch ? null : remoteDefaultBranch;
}
