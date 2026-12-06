using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// Imports the sibling branch's contact files into the current branch as one commit that carries a peer trailer, so the next
/// import starts from there. Call it under the repository's lock, after the merges and before the push. It never changes the sibling branch.
/// </summary>
internal sealed class SiblingImport(Repository repo, IContactFileRules contacts, IFileSystem files, TimeProvider time, string deviceName, ILogger logger)
{
    private const string SiblingBranch = SyncBranches.SiblingBranch;

    /// <summary>
    /// Imports from <paramref name="sibling"/>, the fetched tip. Returns the contact file that stopped the import, if one did:
    /// no commit is made then, and the next pass tries again.
    /// </summary>
    public IReadOnlyList<ISkippedRepositoryFile> Run(Commit sibling)
    {
        var local = repo.Head.Tip;
        var choice = ChooseBase(local, sibling);
        logger.Debug("Import base from {Sibling}: {Source} {Commit}, because {Reason}", SiblingBranch, choice.Source, choice.Commit, choice.Reason);
        if (choice.IsWarning)
        {
            logger.Warning("Importing contact files from {Sibling} with no common version, because {Reason}", SiblingBranch, choice.Reason);
        }

        var basis = HeldContactFiles.Read(choice.Commit is null ? null : repo.Lookup<Commit>(choice.Commit), contacts);
        var theirs = HeldContactFiles.Read(sibling, contacts);
        var result = SiblingImportMerge.Run(contacts, basis, HeldContactFiles.Read(local, contacts), theirs);
        if (result.NothingNew)
        {
            logger.Debug("The import from {Sibling} has nothing new: its contact files are the base's", SiblingBranch);
            return [];
        }

        if (result.Unreadable is { } unreadable)
        {
            return [new MergedSkippedFile(unreadable.RelativePath, $"The import from {SiblingBranch} stopped and the next sync tries again. {unreadable.Reason}", unreadable.RequiresUpdate)];
        }

        foreach (var (path, content) in result.Changes)
        {
            Apply(path, content);
        }

        var author = DeviceSignature.Of(deviceName, time);
        repo.Commit(PeerTrailer.ImportMessage(SiblingBranch, sibling.Sha), author, author, new CommitOptions { AllowEmptyCommit = true });
        logger.Information("Imported contact files from {Sibling} commit {Commit}, changing {Count} files", SiblingBranch, sibling.Sha, result.Changes.Count);
        return [];
    }

    // The commit whose files are the common version, from the newest trailer on each branch's history.
    private BaseChoice ChooseBase(Commit? local, Commit sibling)
    {
        var ancestry = new GitAncestry(repo);
        var mine = PeerTrailerWalk.Find(local, SiblingBranch);
        var theirs = PeerTrailerWalk.Find(sibling, SyncBranches.AppBranch);
        var b = NewestPeerTrailer.Pick(mine.Keys, ancestry);
        var a = NewestPeerTrailer.Pick(theirs.Keys, ancestry);
        if (a.IsUnordered || b.IsUnordered)
        {
            logger.Warning("Importing contact files from {Sibling} with no common version, because its trailers or this branch's name commits in no order", SiblingBranch);
            return new BaseChoice(BaseSource.None, null, "trailers name commits in no order", false);
        }

        return ImportBase.Choose(a.Commit, b.Commit is null ? [] : mine[b.Commit], b.Commit, ancestry);
    }

    private void Apply(string path, byte[]? content)
    {
        if (content is null)
        {
            files.DeleteFile(WorkingTree.PathOf(repo, path));
        }
        else
        {
            WorkingTree.Write(files, repo, path, content);
        }

        Commands.Stage(repo, path);
    }
}
