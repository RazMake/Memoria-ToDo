using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What the background worker needs. Connect sets it and the worker reads it.</summary>
internal static class BackgroundServices
{
    public static ScreenServices<BackgroundRun> Current { get; } = new();
}
