using Memoria.ToDo.Android.Platform;

namespace Memoria.ToDo.Android.Shell;

/// <summary>What Android's widget receiver needs. Connect sets it and the receiver reads it.</summary>
internal static class WidgetServices
{
    public static ScreenServices<HomeWidget> Current { get; } = new();
}
