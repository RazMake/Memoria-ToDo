using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;

namespace Memoria.ToDo.Android.Platform.Tests;

/// <summary>Runs the file system contract on the real Android file system, in a scratch folder removed afterwards. Runs only in the Android test app.</summary>
[Integration]
public sealed class AndroidFileSystemContractTests : FileSystemContract, IDisposable
{
    protected override IFileSystem FileSystem { get; } = AndroidFileSystem.Create();

    protected override string Root { get; } = Path.Combine(Path.GetTempPath(), "android-file-system", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(Root))
        {
            Directory.Delete(Root, recursive: true);
        }
    }
}
