using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Sync.Tests.Integration;

/// <summary>
/// The real file system, except that once <see cref="RefuseWritesTo"/> names a path, every write to a path ending with it fails
/// with an <see cref="IOException"/> and leaves the file whole, as <see cref="IFileSystem.WriteFile"/> promises for a failed write.
/// A write that bypasses this file system is not refused.
/// </summary>
internal sealed class WriteRefusingFileSystem(IFileSystem inner) : IFileSystem
{
    private volatile string? refusedSuffix;

    /// <summary>A decorator over the real file system, as the devices of <see cref="SyncWorld"/> use it.</summary>
    public static WriteRefusingFileSystem OverRealFiles() => new(new LocalFileSystem(new Memoria.ToDo.Desktop.App.WindowsDirectoryIdentity()));

    /// <summary>Refuses writes to the paths ending with this "/" path from now on.</summary>
    public void RefuseWritesTo(string relativePath) =>
        refusedSuffix = relativePath.Replace('/', Path.DirectorySeparatorChar);

    public bool IsSameOrDescendantDirectory(string directory, string ancestor) => inner.IsSameOrDescendantDirectory(directory, ancestor);

    public bool FileExists(string path) => inner.FileExists(path);

    public byte[] ReadFile(string path) => inner.ReadFile(path);

    public void WriteFile(string path, ReadOnlySpan<byte> content)
    {
        if (refusedSuffix is { } suffix && path.EndsWith(suffix, StringComparison.Ordinal))
        {
            throw new IOException($"The write to {path} is refused.");
        }

        inner.WriteFile(path, content);
    }

    public IReadOnlyList<string> ListFiles(string folder) => inner.ListFiles(folder);

    public IReadOnlyList<string> ListFolders(string folder) => inner.ListFolders(folder);

    public void MoveFile(string sourcePath, string targetPath) => inner.MoveFile(sourcePath, targetPath);

    public void DeleteFile(string path) => inner.DeleteFile(path);

    public void DeleteFolder(string path) => inner.DeleteFolder(path);
}
