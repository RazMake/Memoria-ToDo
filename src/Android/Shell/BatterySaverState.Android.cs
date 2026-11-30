using Android.App;
using Android.Content;
using Android.OS;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Reads battery saver from Android's PowerManager at each ask.</summary>
internal sealed class BatterySaverState : IPowerState
{
    public bool IsBatterySaverOn =>
        (Application.Context.GetSystemService(Context.PowerService) as PowerManager)?.IsPowerSaveMode
        ?? throw new InvalidOperationException("Android has no power manager.");
}
