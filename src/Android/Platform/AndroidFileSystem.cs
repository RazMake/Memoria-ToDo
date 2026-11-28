using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Platform;

/// <summary>The file system of an Android device.</summary>
public static class AndroidFileSystem
{
    /// <summary>The file system of this Android device, with Android's containment check.</summary>
    public static IFileSystem Create() => new LocalFileSystem(new AndroidDirectoryIdentity());
}
