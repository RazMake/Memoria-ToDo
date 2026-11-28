using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Desktop.Platform;

/// <summary>The desktop's messages for failures any store call can throw: the shared ones, and the one for a missing repository folder.</summary>
public static class DesktopStoreFailures
{
    /// <summary>
    /// "There is no repository folder yet. Open Configure and choose one." for NoRepositoryFolderException;
    /// otherwise <see cref="StoreFailures.MessageOf"/>'s message, null for a failure it doesn't know.
    /// </summary>
    public static string? MessageOf(Exception failure) => failure is NoRepositoryFolderException
        ? "There is no repository folder yet. Open Configure and choose one."
        : StoreFailures.MessageOf(failure);
}
