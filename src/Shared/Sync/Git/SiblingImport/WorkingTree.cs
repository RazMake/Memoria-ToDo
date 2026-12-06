using LibGit2Sharp;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>Files in a clone's working folder, by path relative to it with "/".</summary>
internal static class WorkingTree
{
    public static string PathOf(Repository repo, string relativePath) =>
        Path.Combine(repo.Info.WorkingDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>Writes the file, making its folders.</summary>
    public static void Write(IFileSystem files, Repository repo, string relativePath, byte[] content) =>
        files.WriteFile(PathOf(repo, relativePath), content);
}
