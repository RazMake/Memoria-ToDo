using LibGit2Sharp;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.SyncAdapters.Tests;

/// <summary>
/// Checks that the committed libgit2 file, libgit2-5853918.so, loads on the emulator when LibGit2Sharp first needs it.
/// The test never sets LibGit2Sharp's native library path, as the app never does. Runs only in the Android test app.
/// </summary>
[Integration]
public sealed class Libgit2LoadingTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("memoria-libgit2-").FullName;

    [Fact]
    public void libgit2_loads_and_reports_the_commit_LibGit2Sharp_pins()
    {
        var version = GlobalSettings.Version;

        Assert.StartsWith("5853918", version.LibGit2CommitSha, StringComparison.Ordinal);
    }

    [Fact]
    public void libgit2_initializes_a_repository_in_a_new_folder_and_opens_it_again()
    {
        var path = Repository.Init(folder);

        Assert.True(Repository.IsValid(path));
        using var repository = new Repository(folder);
        Assert.False(repository.Info.IsBare);
        Assert.True(repository.Info.IsHeadUnborn);
    }

    public void Dispose()
    {
        // Git marks its object files read-only, which Directory.Delete refuses on some systems.
        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(folder, recursive: true);
    }
}
