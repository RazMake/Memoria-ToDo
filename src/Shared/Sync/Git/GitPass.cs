using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>One sync pass on the worker: check, delete, commit, then fetch, merge and push until the remote accepts.</summary>
internal sealed class GitPass(ISyncedRepository repository, ITaskSynchronization tasks, IContactFileRules contacts, IFileSystem files, TimeProvider time, string folder, GitConnection connection, bool importsSiblingBranch, ILogger logger, CancellationToken token)
{
    private const int MaxPushAttempts = 3;

    // What the host listed this pass, once it did; null before, which RememberPending needs when the pass failed early.
    private RemoteBranches? listed;

    private readonly List<ObjectId> knownRemoteTips = new(2);

    /// <summary>
    /// Whether the clone holds work the remote may lack if the pass fails, known once the local checks passed;
    /// null before that, or when it couldn't be worked out.
    /// </summary>
    public bool? PendingIfFailed { get; private set; }

    public GitPassResult Run()
    {
        using var repo = OpenRepository();
        var saved = repo.Network.Remotes["origin"]
            ?? throw new GitFailureException(SyncFailure.Repository, "The repository has no 'origin' remote.");
        SafeRepositoryState.Require(repo);
        var remote = Canonical(repo, saved);

        var commit = new ManagedCommit(repo, new ManagedFiles(tasks.Files, contacts), time, connection.DeviceName);
        RememberRemoteTips(repo);
        try
        {
            return RunWithHost(repo, remote, commit);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            RememberPending(repo, commit);
            throw;
        }
    }

    // managedChanges, when the caller already knows it, saves a second scan of the working tree.
    private void RememberPending(Repository repo, ManagedCommit commit, bool? managedChanges = null)
    {
        PendingIfFailed = null;
        try
        {
            var head = repo.Head.Tip;
            PendingIfFailed = (head is not null && HasCommitsTheRemoteLacks(repo, head)) || (managedChanges ?? commit.HasManagedChanges());
        }
        catch (Exception ex) when (ex is LibGit2SharpException or IOException or UnauthorizedAccessException)
        {
            // No pending value is better than a guessed one; the pass fails for its own reason.
        }
    }

    // The tips of the remote's branches as the clone last fetched them, kept when the pass starts and after each fetch, never after a
    // push: a push whose command then fails must still leave its commits pending. Only memoria-todo and the old branch count: the
    // pass never pushes anywhere else. The old branch is the one the host listed, else the checked out one.
    private void RememberRemoteTips(Repository repo)
    {
        var old = listed is not null ? listed.OldBranch : repo.Head.FriendlyName;
        knownRemoteTips.Clear();
        foreach (var name in old is null || old == SyncBranches.AppBranch ? new[] { SyncBranches.AppBranch } : new[] { SyncBranches.AppBranch, old })
        {
            if (repo.Refs[$"refs/remotes/origin/{name}"]?.ResolveToDirectReference()?.Target is { } tip)
            {
                knownRemoteTips.Add(tip.Id);
            }
        }
    }

    private bool HasCommitsTheRemoteLacks(Repository repo, Commit head)
    {
        var filter = new CommitFilter { IncludeReachableFrom = head, ExcludeReachableFrom = knownRemoteTips.Count == 0 ? null : knownRemoteTips };
        return repo.Commits.QueryBy(filter).Any();
    }

    private GitPassResult RunWithHost(Repository repo, Remote remote, ManagedCommit commit)
    {
        var branches = listed = MoveToAppBranch(repo, remote);
        PrepareFiles();
        var merge = new DomainMerge(repo, tasks.Files, contacts, time, connection.DeviceName, logger);
        var legacy = new LegacyContactFiles(repo, contacts, files, logger);
        var import = new SiblingImport(repo, contacts, files, time, connection.DeviceName, logger);
        IReadOnlyList<ISkippedRepositoryFile> importSkipped = [];
        var commitLocalChanges = () =>
        {
            legacy.Move();
            commit.Run();
        };
        repository.Update(folder, commitLocalChanges);

        var knownApp = TrackedTip(repo, SyncBranches.AppBranch)?.Id;
        var knownOld = branches.OldBranch is null ? null : TrackedTip(repo, branches.OldBranch)?.Id;
        var fetched = false;
        var merged = false;
        var pushed = false;
        for (var attempt = 1; ; attempt++)
        {
            token.ThrowIfCancellationRequested();
            Commit? appTip = null;
            Commit? oldTip = null;
            if (branches.Any)
            {
                branches.Fetch(repo, token);
                RememberRemoteTips(repo);
                appTip = branches.HasAppBranch ? TrackedTip(repo, SyncBranches.AppBranch) : null;
                oldTip = branches.OldBranch is null ? null : TrackedTip(repo, branches.OldBranch);
                var siblingTip = branches.HasSiblingBranch ? TrackedTip(repo, SyncBranches.SiblingBranch) : null;
                fetched |= (appTip is not null && appTip.Id != knownApp) || (oldTip is not null && oldTip.Id != knownOld);
                knownApp = appTip?.Id ?? knownApp;
                knownOld = oldTip?.Id ?? knownOld;
                repository.Update(folder, () =>
                {
                    commitLocalChanges();
                    merged |= MergeAppBranch(repo, merge, appTip);
                    merged |= MergeOldBranch(repo, merge, oldTip, branches);
                    importSkipped = siblingTip is null ? [] : import.Run(siblingTip);
                });
            }

            var head = repo.Head.Tip;
            var upToDate = head is null || head.Id == appTip?.Id;
            if (upToDate)
            {
                // Nothing to push, so a push can't prove the key may write: check it, so a read-only or revoked key shows.
                WriteAccessCheck.Run(AddressParser.Parse(remote.Url));
            }

            string? reason = null;
            if (upToDate || Push(repo, remote, out reason))
            {
                pushed |= !upToDate;
                if (!upToDate && !branches.HasAppBranch)
                {
                    logger.Information("The push created the branch {Branch} on the remote", SyncBranches.AppBranch);
                }

                // A failure while the transport closes can still end this pass, so the value is kept before returning.
                var managedChanges = commit.HasManagedChanges();
                RememberPending(repo, commit, managedChanges);
                return new GitPassResult(managedChanges) { Skipped = [.. legacy.Skipped, .. merge.Skipped, .. importSkipped], Fetched = fetched, Merged = merged, Pushed = pushed };
            }

            branches = branches with { HasAppBranch = true };
            if (attempt == MaxPushAttempts)
            {
                var detail = reason is null ? string.Empty : $" The host said: {reason}";
                throw new GitFailureException(SyncFailure.PushRejected, $"The remote rejected the push {MaxPushAttempts} times.{detail}");
            }
        }
    }

    private static Commit? TrackedTip(Repository repo, string branch) => repo.Branches[$"origin/{branch}"]?.Tip;

    // Joins the fetched memoria-todo into the clone's branch. Returns whether both had commits the other lacked.
    private bool MergeAppBranch(Repository repo, DomainMerge merge, Commit? tip)
    {
        if (tip is null || repo.Head.Tip is not { } local)
        {
            return false;
        }

        var diverged = HasDiverged(repo, local, tip);
        if (merge.Run(local, tip, SyncBranches.AppBranch))
        {
            logger.Debug("Merged origin/{Branch}, because the remote has commits this clone lacks", SyncBranches.AppBranch);
        }

        return diverged;
    }

    // The bridge: an older app version still pushes the old branch, so its commits merge into memoria-todo. Returns whether both had commits the other lacked.
    private bool MergeOldBranch(Repository repo, DomainMerge merge, Commit? tip, RemoteBranches branches)
    {
        if (tip is null || branches.OldBranch is not { } old || repo.Head.Tip is not { } local)
        {
            return false;
        }

        var diverged = HasDiverged(repo, local, tip);
        if (merge.Run(local, tip, old))
        {
            var why = branches.HasAppBranch ? "it holds commits this clone lacks" : $"the remote has no {SyncBranches.AppBranch} yet";
            logger.Debug("Merged origin/{OldBranch}, because {Reason}", old, why);
            logger.Warning("Merged commits from the old branch {OldBranch} into {Branch}; an older app version is still in use", old, SyncBranches.AppBranch);
        }
        else
        {
            logger.Debug("The old branch {OldBranch} has nothing new for {Branch}", old, SyncBranches.AppBranch);
        }

        return diverged;
    }

    // Whether the local and the remote tips each hold commits the other lacks, so combining them takes a merge.
    private static bool HasDiverged(Repository repo, Commit local, Commit remote)
    {
        if (local.Id == remote.Id)
            return false;
        var divergence = repo.ObjectDatabase.CalculateHistoryDivergence(local, remote);
        return divergence.AheadBy > 0 && divergence.BehindBy > 0;
    }

    private Repository OpenRepository() =>
        Repository.IsValid(folder)
            ? new Repository(folder)
            : throw new GitFailureException(SyncFailure.Repository, "The selected folder is not a Git repository.");

    private static Remote Canonical(Repository repo, Remote saved)
    {
        string canonical;
        try
        {
            canonical = AddressParser.Parse(saved.Url).Text;
        }
        catch (ArgumentException ex)
        {
            throw new GitFailureException(SyncFailure.Repository, $"The repository's 'origin' address is not a usable SSH address. {ex.Message}", ex);
        }

        return OriginRemote.Ensure(repo, canonical).Remote;
    }

    // Puts the clone on memoria-todo before any file changes, and returns the remote's branches the pass uses. A clone on the old
    // branch is renamed, which keeps its history and unpushed commits; any other checked out branch is refused.
    private RemoteBranches MoveToAppBranch(Repository repo, Remote remote)
    {
        var current = repo.Head.FriendlyName;
        var branches = RemoteBranches.Read(repo.Network.ListReferences(remote), current, importsSiblingBranch);
        if (current == SyncBranches.AppBranch)
        {
            return branches;
        }

        if (repo.Head.Tip is null)
        {
            repo.Refs.Add("HEAD", $"refs/heads/{SyncBranches.AppBranch}", allowOverwrite: true);
            return branches;
        }

        if (current != branches.OldBranch)
        {
            throw new GitFailureException(SyncFailure.Repository, $"The checked out branch '{current}' is not '{SyncBranches.AppBranch}', the only branch Sync works on.");
        }

        if (repo.Branches[SyncBranches.AppBranch] is not null)
        {
            throw new GitFailureException(SyncFailure.Repository, $"The checked out branch '{current}' can't become '{SyncBranches.AppBranch}', because the clone already has a branch with that name.");
        }

        repo.Branches.Rename(repo.Head, SyncBranches.AppBranch);
        logger.Information("Renamed the checked out branch {OldBranch} to {Branch}, keeping its commits", current, SyncBranches.AppBranch);
        return branches;
    }

    private void PrepareFiles()
    {
        try
        {
            tasks.EnsureSettings();
            DeleteExpiredTasks();
        }
        catch (InvalidDataException ex)
        {
            throw new GitFailureException(SyncFailure.InvalidFile, ex.Message, ex);
        }
    }

    // The deletions are saved when only a notice failed after them, so the pass logs that and carries on to commit and push them.
    private void DeleteExpiredTasks()
    {
        try
        {
            tasks.DeleteExpiredTasks();
        }
        catch (NoticeFailedException ex)
        {
            logger.Error(ex, "Deleted the expired tasks, but a notice failed after it");
        }
    }

    // Returns false when the remote rejected the push because it moved on.
    // The host's reason, when it gave one, is returned in reason.
    private static bool Push(Repository repo, Remote remote, out string? reason)
    {
        var rejected = false;
        string? hostReason = null;
        try
        {
            repo.Network.Push(remote, $"refs/heads/{SyncBranches.AppBranch}:refs/heads/{SyncBranches.AppBranch}", new PushOptions
            {
                OnPushStatusError = error =>
                {
                    rejected = true;
                    hostReason = error.Message;
                },
            });
        }
        catch (NonFastForwardException)
        {
            rejected = true;
        }

        reason = hostReason;
        return !rejected;
    }
}
