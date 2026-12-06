using LibGit2Sharp;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// Moves the old-layout contact files in a clone's working folder to the paths Contacts gives them. Call it under the repository's
/// lock, before committing, so the commit records each old file's deletion.
/// </summary>
internal sealed class LegacyContactFiles(Repository repo, IContactFileRules contacts, IFileSystem files, ILogger logger)
{
    private readonly Dictionary<string, ISkippedRepositoryFile> skipped = new(StringComparer.Ordinal);

    /// <summary>The old files left where they are because they couldn't be folded, as of the last <see cref="Move"/>.</summary>
    public IReadOnlyList<ISkippedRepositoryFile> Skipped => [.. skipped.Values];

    /// <summary>
    /// Moves each old file to its new path when that has no file, else folds it into the new file and deletes it.
    /// Files Contacts doesn't map stay.
    /// </summary>
    public void Move()
    {
        skipped.Clear();
        foreach (var move in LegacyContactPaths.In(ExistingPaths(), contacts))
        {
            var oldFile = FullPath(move.OldPath);
            var newFile = FullPath(move.NewPath);
            if (!files.FileExists(oldFile))
            {
                continue;
            }

            if (!files.FileExists(newFile))
            {
                RecordDeletion(move);
                files.MoveFile(oldFile, newFile);
                logger.Information("Moved {OldPath} to {NewPath}", move.OldPath, move.NewPath);
                continue;
            }

            var newBytes = files.ReadFile(newFile);
            if (!LegacyContactFold.TryFold(contacts, move, files.ReadFile(oldFile), newBytes, logger, skipped, out var folded))
            {
                continue;
            }

            RecordDeletion(move);
            if (!FileMergePlan.SameContent(folded, newBytes))
            {
                files.WriteFile(newFile, folded);
            }

            files.DeleteFile(oldFile);
        }
    }

    // Tracked files, and the changed ones, so a file git hasn't seen yet counts too.
    private HashSet<string> ExistingPaths()
    {
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in repo.Index)
        {
            paths.Add(entry.Path);
        }

        foreach (var entry in repo.RetrieveStatus(new StatusOptions { IncludeUntracked = true, RecurseUntrackedDirs = true }))
        {
            paths.Add(entry.FilePath);
        }

        return paths;
    }

    // Git lists a deletion only for a file it knows, so a file it hasn't seen yet is added to the index first.
    private void RecordDeletion(LegacyMove move)
    {
        if (repo.Index[move.OldPath] is null)
        {
            Commands.Stage(repo, move.OldPath);
        }
    }

    private string FullPath(string relativePath) => WorkingTree.PathOf(repo, relativePath);
}
