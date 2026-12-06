using LibGit2Sharp;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// The remote branches a pass or a new clone uses: <see cref="SyncBranches.AppBranch"/>, when the remote has it, the old branch,
/// and <see cref="SyncBranches.SiblingBranch"/>, when the remote has it and the import of its contact files is on.
/// </summary>
internal sealed record RemoteBranches(bool HasAppBranch, string? OldBranch, bool HasSiblingBranch)
{
    private const string HeadsPrefix = "refs/heads/";

    /// <param name="references">What the remote lists.</param>
    /// <param name="currentBranch">The clone's checked out branch, which settles the default when the remote doesn't name one.</param>
    /// <param name="importsSibling">Whether the sibling branch is used at all; when false it is never recorded, so never fetched.</param>
    public static RemoteBranches Read(IEnumerable<Reference> references, string currentBranch, bool importsSibling)
    {
        var list = references.ToList();
        var heads = list.Select(r => r.CanonicalName).Where(name => name.StartsWith(HeadsPrefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal);

        // An app branch is never the old branch, so it must not settle which branch is the default.
        var defaultBranch = RemoteBranch.Find(list, SyncBranches.OldBranchOf(currentBranch) ?? string.Empty);
        var old = SyncBranches.OldBranchOf(defaultBranch);
        return new RemoteBranches(
            heads.Contains(HeadsPrefix + SyncBranches.AppBranch),
            old is not null && heads.Contains(HeadsPrefix + old) ? old : null,
            importsSibling && heads.Contains(HeadsPrefix + SyncBranches.SiblingBranch));
    }

    /// <summary>Whether the remote has any branch to fetch.</summary>
    public bool Any => HasAppBranch || OldBranch is not null || HasSiblingBranch;

    /// <summary>Fetches only these branches into <c>refs/remotes/origin/</c>, never the others the remote has.</summary>
    public void Fetch(Repository repo, CancellationToken token)
    {
        var branches = new List<string>(3);
        if (HasAppBranch)
        {
            branches.Add(SyncBranches.AppBranch);
        }

        if (OldBranch is not null)
        {
            branches.Add(OldBranch);
        }

        if (HasSiblingBranch)
        {
            branches.Add(SyncBranches.SiblingBranch);
        }

        if (branches.Count == 0)
        {
            return;
        }

        Commands.Fetch(repo, "origin", branches.Select(b => $"+refs/heads/{b}:refs/remotes/origin/{b}"),
            new FetchOptions { TagFetchMode = TagFetchMode.None, OnTransferProgress = _ => !token.IsCancellationRequested }, null);
    }
}
