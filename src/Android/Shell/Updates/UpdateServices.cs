using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What the screens' starts need to check for updates. Connect sets it and the entry services read it.</summary>
internal static class UpdateServices
{
    public static ScreenServices<UpdateCheck> Current { get; } = new();
}
