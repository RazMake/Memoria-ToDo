namespace Memoria.ToDo.Android.Shell.Tests;

/// <summary>Records the background work Shell asks for, in order, instead of calling WorkManager.</summary>
internal sealed class FakeWorkScheduler : IWorkScheduler
{
    private readonly List<BackgroundWork> _scheduled = [];

    /// <summary>Every work Shell scheduled, oldest first.</summary>
    public IReadOnlyList<BackgroundWork> Scheduled
    {
        get { lock (_scheduled) { return [.. _scheduled]; } }
    }

    public void Schedule(BackgroundWork work)
    {
        lock (_scheduled) { _scheduled.Add(work); }
    }
}

/// <summary>Whether the phone is in battery saver, which a test changes by hand.</summary>
internal sealed class FakePowerState : IPowerState
{
    public bool IsBatterySaverOn { get; set; }
}
