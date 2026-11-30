namespace Memoria.ToDo.Android.Shell;

/// <summary>What Shell reads of the phone's power, now, at each run.</summary>
internal interface IPowerState
{
    bool IsBatterySaverOn { get; }
}
