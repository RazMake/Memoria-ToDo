using System.Text;
using LibGit2Sharp;

namespace Memoria.ToDo.Shared.Sync.Tests.Integration;

/// <summary>
/// A bare repository the test SSH server serves as the shared origin, made and read with real LibGit2Sharp.
/// Its default branch is <see cref="OldBranch"/>, where devices of an older app version sync; an updated app syncs
/// <see cref="AppBranch"/> (docs/architecture/sync.md). So <see cref="Commit"/>, <see cref="Remove"/>, and the "...OnMain" readers
/// stand for the updated app's branch: <see cref="AppBranch"/>, or <see cref="OldBranch"/> until the app has created it.
/// The members named <c>...On</c>, <c>TipOf</c>, and <c>CommitOnOldBranch</c> name their branch.
/// </summary>
internal sealed class OriginRepository
{
    public const string OldBranch = "main";
    public const string AppBranch = "memoria-todo";

    private OriginRepository(string path) => Path = path;

    public string Path { get; }

    /// <summary>Makes an empty bare repository whose default branch, main, does not exist yet.</summary>
    public static OriginRepository CreateUnborn(string path)
    {
        Repository.Init(path, isBare: true);
        File.WriteAllText(System.IO.Path.Combine(path, "HEAD"), $"ref: refs/heads/{OldBranch}\n");
        return new OriginRepository(path);
    }

    /// <summary>Makes a bare repository whose main, the old branch, starts with <paramref name="files"/>.</summary>
    public static OriginRepository CreateWith(string path, IReadOnlyDictionary<string, string> files)
    {
        var origin = CreateUnborn(path);
        origin.CommitOnOldBranch(files, "Seed");
        return origin;
    }

    /// <summary>The branch an updated device's commits and the "...OnMain" readers use: the app's branch once it exists, else the old one.</summary>
    private string LiveBranch()
    {
        using var repo = new Repository(Path);
        return repo.Branches[AppBranch] is null ? OldBranch : AppBranch;
    }

    /// <summary>Adds a commit on the app's branch, as an updated device's push would, setting each file to the given text. Before that branch exists it starts from the old branch's tip.</summary>
    public string Commit(IReadOnlyDictionary<string, string> files, string message) =>
        CommitOn(AppBranch, files, message, fromBranch: OldBranch);

    /// <summary>Adds a commit on the old branch, as a device of an older app version would push it.</summary>
    public string CommitOnOldBranch(IReadOnlyDictionary<string, string> files, string message) =>
        CommitOn(OldBranch, files, message);

    /// <summary>Adds a commit on <paramref name="branch"/>, setting each file to the given text; when the branch doesn't exist yet, it starts from <paramref name="fromBranch"/>'s tip, or has no parent.</summary>
    public string CommitOn(string branch, IReadOnlyDictionary<string, string> files, string message, string? fromBranch = null)
    {
        using var repo = new Repository(Path);
        var parent = (repo.Branches[branch] ?? (fromBranch is null ? null : repo.Branches[fromBranch]))?.Tip;
        var tree = parent is null ? new TreeDefinition() : TreeDefinition.From(parent);
        foreach (var (file, text) in files)
        {
            using var content = new MemoryStream(Encoding.UTF8.GetBytes(text));
            tree.Add(file, repo.ObjectDatabase.CreateBlob(content), Mode.NonExecutableFile);
        }

        return Write(repo, branch, tree, parent, message);
    }

    /// <summary>Adds a commit on the app's branch that deletes one file, as an updated device's push of a deletion would.</summary>
    public string Remove(string file, string message) => RemoveOn(AppBranch, file, message, fromBranch: OldBranch);

    /// <summary>Adds a commit on <paramref name="branch"/> that deletes one file.</summary>
    public string RemoveOn(string branch, string file, string message, string? fromBranch = null)
    {
        using var repo = new Repository(Path);
        var parent = (repo.Branches[branch] ?? (fromBranch is null ? null : repo.Branches[fromBranch]))!.Tip;
        var tree = TreeDefinition.From(parent);
        tree.Remove(file);
        return Write(repo, branch, tree, parent, message);
    }

    /// <summary>Points <paramref name="branch"/> at the tip of <paramref name="otherBranch"/>, which stands for a commit the origin got while the clones had not seen the branch's older tip.</summary>
    public void PointAtTipOf(string branch, string otherBranch)
    {
        using var repo = new Repository(Path);
        repo.Refs.Add($"refs/heads/{branch}", repo.Branches[otherBranch]!.Tip.Id, allowOverwrite: true);
    }

    private static string Write(Repository repo, string branch, TreeDefinition tree, Commit? parent, string message)
    {
        var signature = new Signature("Other device", "other@example.org", DateTimeOffset.UtcNow);
        var commit = repo.ObjectDatabase.CreateCommit(
            signature, signature, message, repo.ObjectDatabase.CreateTree(tree), parent is null ? [] : [parent], prettifyMessage: false);
        repo.Refs.Add($"refs/heads/{branch}", commit.Id, allowOverwrite: true);
        return commit.Sha;
    }

    /// <summary>The names of the branches the origin has, in order.</summary>
    public IReadOnlyList<string> BranchNames
    {
        get
        {
            using var repo = new Repository(Path);
            return [.. repo.Branches.Select(branch => branch.FriendlyName).Order(StringComparer.Ordinal)];
        }
    }

    /// <summary>The branch the origin's HEAD, its default, names.</summary>
    public string DefaultBranch
    {
        get
        {
            using var repo = new Repository(Path);
            return repo.Refs.Head.TargetIdentifier.Replace("refs/heads/", "", StringComparison.Ordinal);
        }
    }

    /// <summary>The commit the branch points at, or null while it does not exist.</summary>
    public string? TipOf(string branch)
    {
        using var repo = new Repository(Path);
        return repo.Branches[branch]?.Tip.Sha;
    }

    /// <summary>The message of the commit the branch points at, or null while it does not exist.</summary>
    public string? TipMessageOf(string branch)
    {
        using var repo = new Repository(Path);
        return repo.Branches[branch]?.Tip.Message;
    }

    /// <summary>Whether the commit the branch points at has exactly the tree of its first parent, so it changes no file.</summary>
    public bool TipChangesNoFile(string branch)
    {
        using var repo = new Repository(Path);
        var tip = repo.Branches[branch]!.Tip;
        return tip.Tree.Sha == tip.Parents.First().Tree.Sha;
    }

    /// <summary>The messages of every commit reachable from the branch, newest first; empty while it does not exist.</summary>
    public IReadOnlyList<string> MessagesOn(string branch)
    {
        using var repo = new Repository(Path);
        return repo.Branches[branch] is { } found ? [.. found.Commits.Select(commit => commit.Message)] : [];
    }

    /// <summary>The text of a file on the branch, or null when the branch or the file does not exist.</summary>
    public string? ReadOn(string branch, string file)
    {
        using var repo = new Repository(Path);
        return repo.Branches[branch]?.Tip[file]?.Target is Blob blob ? blob.GetContentText() : null;
    }

    /// <summary>The paths of every file on the branch under <paramref name="folder"/>, one level deep.</summary>
    public IReadOnlyList<string> FilesOn(string branch, string folder)
    {
        using var repo = new Repository(Path);
        return repo.Branches[branch]?.Tip[folder]?.Target is Tree tree
            ? [.. tree.Select(entry => entry.Path)]
            : [];
    }

    /// <summary>The commit the updated app's branch points at, or null while it and main do not exist.</summary>
    public string? MainTip => TipOf(LiveBranch());

    /// <summary>Who made the commit the updated app's branch points at and what it says, or null while there is none.</summary>
    public (string AuthorName, string AuthorEmail, string Message)? MainTipCommit
    {
        get
        {
            using var repo = new Repository(Path);
            return repo.Branches[LiveBranch()]?.Tip is { } tip ? (tip.Author.Name, tip.Author.Email, tip.Message) : null;
        }
    }

    public int MainCommitCount
    {
        get
        {
            using var repo = new Repository(Path);
            return repo.Branches[LiveBranch()]?.Commits.Count() ?? 0;
        }
    }

    /// <summary>The text of a file on the updated app's branch, or null when it or the file does not exist.</summary>
    public string? ReadOnMain(string file) => ReadOn(LiveBranch(), file);

    /// <summary>The exact bytes of a file on the updated app's branch, or null when it or the file does not exist.</summary>
    public byte[]? ReadBytesOnMain(string file) => ReadBytesOn(LiveBranch(), file);

    /// <summary>The exact bytes of a file on the branch, or null when the branch or the file does not exist.</summary>
    public byte[]? ReadBytesOn(string branch, string file)
    {
        using var repo = new Repository(Path);
        if (repo.Branches[branch]?.Tip[file]?.Target is not Blob blob)
            return null;
        using var content = blob.GetContentStream();
        using var copy = new MemoryStream();
        content.CopyTo(copy);
        return copy.ToArray();
    }

    /// <summary>The paths of every file on the updated app's branch under <paramref name="folder"/>.</summary>
    public IReadOnlyList<string> FilesOnMain(string folder) => FilesOn(LiveBranch(), folder);
}
