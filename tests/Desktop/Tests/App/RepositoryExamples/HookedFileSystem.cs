using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The shared in-memory file system, with hooks for the moments a test needs to interfere: just before each write, which can
/// fail it or make another writer's file appear, and each delete or move, which can fail it. Everything else is the wrapped fake.
/// </summary>
internal sealed class HookedFileSystem(FakeFileSystem inner) : IFileSystem
{
    private int writes;

    /// <summary>Runs at the start of every write, with the number of writes so far counting this one (from 1) and the path. It may throw to fail that write.</summary>
    public Action<int, string>? OnWrite { get; set; }

    /// <summary>Gives the failure a delete of the path should throw, or null to let it through.</summary>
    public Func<string, Exception?>? DeleteFailure { get; set; }

    public bool IsSameOrDescendantDirectory(string directory, string ancestor) => inner.IsSameOrDescendantDirectory(directory, ancestor);

    public bool FileExists(string path) => inner.FileExists(path);

    public byte[] ReadFile(string path) => inner.ReadFile(path);

    public void WriteFile(string path, ReadOnlySpan<byte> content)
    {
        OnWrite?.Invoke(++writes, path);
        inner.WriteFile(path, content);
    }

    public IReadOnlyList<string> ListFiles(string folder) => inner.ListFiles(folder);

    public IReadOnlyList<string> ListFolders(string folder) => inner.ListFolders(folder);

    /// <summary>Gives the failure a move from the source path to the target path should throw, or null to let it through.</summary>
    public Func<string, string, Exception?>? MoveFailure { get; set; }

    public void MoveFile(string sourcePath, string targetPath)
    {
        if (MoveFailure?.Invoke(sourcePath, targetPath) is { } failure)
            throw failure;
        inner.MoveFile(sourcePath, targetPath);
    }

    public void DeleteFile(string path)
    {
        if (DeleteFailure?.Invoke(path) is { } failure)
            throw failure;
        inner.DeleteFile(path);
    }

    public void DeleteFolder(string path) => inner.DeleteFolder(path);
}
