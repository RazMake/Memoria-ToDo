using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The LibGit2Sharp and SSH.NET implementation of <see cref="IGitOperations"/>. Its native calls run on the caller's worker thread.</summary>
internal sealed class NativeGitOperations(ISyncedRepository repository, ITaskSynchronization tasks, IContactFileRules contacts, IFileSystem files, TimeProvider time, OwnedWorker worker, bool importsSiblingBranch, ILogger logger) : IGitOperations
{
    private const string SyncedKey = "memoria.lastSuccessfulSync";
    private const string FingerprintKey = "memoria.deviceKeyFingerprint";

    public GitReceipt? ReadReceipt(string folder)
    {
        GitSettingsIsolation.Apply();
        if (!Repository.IsValid(folder))
        {
            return null;
        }

        using var repo = new Repository(folder);
        var synced = repo.Config.Get<string>(SyncedKey, ConfigurationLevel.Local)?.Value;
        var fingerprint = repo.Config.Get<string>(FingerprintKey, ConfigurationLevel.Local)?.Value;
        return synced is not null && fingerprint is not null
            && DateTimeOffset.TryParseExact(synced, "O", null, System.Globalization.DateTimeStyles.RoundtripKind, out var at)
                ? new GitReceipt(at, fingerprint)
                : null;
    }

    public void WriteReceipt(string folder, GitReceipt receipt)
    {
        GitSettingsIsolation.Apply();
        using var repo = new Repository(folder);
        repo.Config.Set(SyncedKey, receipt.LastSuccessfulSync.ToString("O", System.Globalization.CultureInfo.InvariantCulture), ConfigurationLevel.Local);
        repo.Config.Set(FingerprintKey, receipt.KeyFingerprint, ConfigurationLevel.Local);
    }

    public string? ReadOrigin(string folder)
    {
        GitSettingsIsolation.Apply();
        if (!Repository.IsValid(folder))
        {
            return null;
        }

        using var repo = new Repository(folder);
        return repo.Network.Remotes["origin"]?.Url;
    }

    public void UseExisting(string folder, SshAddress address)
    {
        GitSettingsIsolation.Apply();
        if (!Repository.IsValid(folder))
        {
            throw new GitFailureException(SyncFailure.Repository, "The folder is not a Git repository.");
        }

        using var repo = new Repository(folder);
        if (repo.Info.IsBare || !SamePath(repo.Info.WorkingDirectory, folder))
        {
            throw new GitFailureException(SyncFailure.Repository, "The folder is not the top of a Git working copy.");
        }

        SafeRepositoryState.Require(repo);
        var hadOrigin = repo.Network.Remotes["origin"] is not null;
        if (OriginRemote.Ensure(repo, address.Text).Changed && hadOrigin)
        {
            repo.Config.Unset(SyncedKey, ConfigurationLevel.Local);
            repo.Config.Unset(FingerprintKey, ConfigurationLevel.Local);
        }
    }

    public Task Clone(GitConnection connection, SshAddress address, string folder, CancellationToken cancellationToken)
    {
        // Only a clone that started owns the folder's contents; a refused non-empty folder is never touched.
        var started = false;
        var created = false;
        return Run(connection, cancellationToken, () =>
        {
            created = !Directory.Exists(folder);
            if (!created && Directory.EnumerateFileSystemEntries(folder).Any())
            {
                throw new GitFailureException(SyncFailure.Repository, "The folder for the clone isn't empty.");
            }

            started = true;
            CloneAppBranch(address, folder, cancellationToken);
            WriteAccessCheck.Run(address);
            return true;
        }, () =>
        {
            if (started)
            {
                FolderCleaner.Clear(folder, created);
            }
        });
    }

    // Not Repository.Clone, which fetches every branch: only memoria-todo, the old branch, and, where the import is on, memoria-obsidian
    // come down. The clone starts on memoria-todo, made from the old branch when the remote lacks it, or with no commits when the
    // remote has neither; then the sibling's contact files, if any, are written uncommitted, so the first pass commits them.
    // The old contact files move before the preparation step sees the folder.
    private void CloneAppBranch(SshAddress address, string folder, CancellationToken token)
    {
        Repository.Init(folder);
        using var repo = new Repository(folder);
        var remote = repo.Network.Remotes.Add("origin", address.Text);
        var branches = RemoteBranches.Read(repo.Network.ListReferences(remote), repo.Head.FriendlyName, importsSiblingBranch);
        branches.Fetch(repo, token);

        repo.Refs.Add("HEAD", $"refs/heads/{SyncBranches.AppBranch}", allowOverwrite: true);
        var source = branches.HasAppBranch ? SyncBranches.AppBranch : branches.OldBranch;
        if (source is null)
        {
            logger.Debug("The remote has no branch to start {Branch} from, so the new clone starts it with no commits", SyncBranches.AppBranch);
            if (branches.HasSiblingBranch)
            {
                SeedFromSibling(repo);
            }

            return;
        }

        var tip = repo.Branches[$"origin/{source}"].Tip;
        repo.Refs.Add($"refs/heads/{SyncBranches.AppBranch}", tip.Id);
        repo.Reset(ResetMode.Hard, tip);
        logger.Debug("The new clone starts {Branch} from origin/{Source}", SyncBranches.AppBranch, source);
        new LegacyContactFiles(repo, contacts, files, logger).Move();
    }

    // Writes the sibling's contact files into the working folder, uncommitted, so the preparation step sees a clone that has contacts.
    private void SeedFromSibling(Repository repo)
    {
        var tip = repo.Branches[$"origin/{SyncBranches.SiblingBranch}"].Tip;
        var held = HeldContactFiles.Read(tip, contacts);
        foreach (var (path, content) in held)
        {
            WorkingTree.Write(files, repo, path, content);
        }

        logger.Information("The new clone starts with {Count} contact files from {Sibling} commit {Commit}", held.Count, SyncBranches.SiblingBranch, tip.Sha);
    }

    public async Task<GitPassResult> RunPass(GitConnection connection, string folder, CancellationToken cancellationToken)
    {
        var pass = new GitPass(repository, tasks, contacts, files, time, folder, connection, importsSiblingBranch, logger, cancellationToken);
        try
        {
            return await Run(connection, cancellationToken, pass.Run).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && pass.PendingIfFailed is { } pending)
        {
            throw new PassFailedException(ex, pending);
        }
    }

    // The operation ends only after its transport cleanup, so a command's exit status, which arrives after its output,
    // can still fail an operation whose body returned normally. The scope is cleared before the first await, on the
    // worker thread that set it. onFailure undoes the operation's changes once its failure is known.
    private async Task<T> Run<T>(GitConnection connection, CancellationToken token, Func<T> body, Action? onFailure = null)
    {
        GitSettingsIsolation.Apply();
        SshRegistration.Ensure();
        var scope = OperationScope.Enter(connection, token, time);
        T result = default!;
        Exception? error = null;
        try
        {
            result = body();
        }
        catch (Exception ex)
        {
            error = ex;
        }
        finally
        {
            scope.Dispose();
        }

        await connection.Cleanup.WhenAllAsync().ConfigureAwait(false);
        // A caller cancel that arrives while the transport closes still ends the operation as cancelled, never as success.
        Exception? failure = error is not null ? Translate(error, scope, token)
            : token.IsCancellationRequested ? new OperationCanceledException(token)
            : scope.Failure;
        if (failure is null)
        {
            return result;
        }

        if (onFailure is not null)
        {
            // Local file work belongs on the owned worker, not on whichever thread the awaits resumed on.
            try
            {
                await worker.Run(onFailure).ConfigureAwait(false);
            }
            catch (Exception undo) when (failure is GitFailureException git)
            {
                // The undo failing must not hide why the operation failed: same kind, and both reasons in the details.
                throw new GitFailureException(git.Kind, $"{git.Message} Undoing the changes also failed: {undo.Message}", new AggregateException(git, undo));
            }
            catch (Exception undo) when (failure is OperationCanceledException && undo is IOException or UnauthorizedAccessException)
            {
                // A plain cancel stays a cancel, but one whose undo failed left files behind, which the user must hear about.
                throw new IOException($"The operation was cancelled, but undoing its changes failed, so some files may remain in the folder: {undo.Message}",
                    new AggregateException(failure, undo));
            }
        }

        throw failure;
    }

    private static Exception Translate(Exception ex, OperationScope scope, CancellationToken token) => ex switch
    {
        _ when token.IsCancellationRequested => new OperationCanceledException(token),
        GitFailureException or OperationCanceledException => ex,
        _ when scope.Failure is { } failure => failure,
        LibGit2SharpException => new GitFailureException(SyncFailure.Repository, ex.Message, ex),
        _ when FailureReport.IsLocalStorage(ex) => FailureReport.ToLocalFailure(ex),
        _ => ex,
    };

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)), Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
