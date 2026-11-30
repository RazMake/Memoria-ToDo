namespace Memoria.ToDo.Android.Shell;

/// <summary>Stands in for WorkManager and PowerManager where there are none, such as on the PC: it schedules nothing, and the phone is never in battery saver.</summary>
internal sealed class NoBackground : IWorkScheduler, IPowerState
{
    public static NoBackground Instance { get; } = new();

    public bool IsBatterySaverOn => false;

    public void Schedule(BackgroundWork work)
    {
    }
}
