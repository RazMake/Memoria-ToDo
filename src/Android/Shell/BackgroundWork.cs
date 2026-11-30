namespace Memoria.ToDo.Android.Shell;

/// <summary>The kinds of background work Shell schedules.</summary>
internal enum BackgroundKind
{
    PeriodicSync,
    Push,
}

/// <summary>
/// One unique background work and the conditions it asks for. See docs/architecture/android/shell.md, "Sync runs while the
/// app is open, and every few hours in the background". <paramref name="Every"/> is null for work that runs once.
/// </summary>
internal sealed record BackgroundWork(
    BackgroundKind Kind, string Name, TimeSpan? Every, bool RequiresNetwork, bool RequiresBatteryNotLow, bool KeepsExisting)
{
    /// <summary>The sync every few hours. It skips a run in battery saver, and leaves a failed pass to the next run.</summary>
    public static BackgroundWork PeriodicSync { get; } =
        new(BackgroundKind.PeriodicSync, "memoria-sync", TimeSpan.FromHours(4), true, true, true);

    /// <summary>The push after the user leaves with changes waiting. It ignores battery saver, and asks for a retry while changes wait.</summary>
    public static BackgroundWork Push { get; } = new(BackgroundKind.Push, "memoria-push", null, true, false, true);

    private static readonly BackgroundWork[] All = [PeriodicSync, Push];

    /// <summary>Whether a run of this work skips while the phone is in battery saver.</summary>
    public bool SkipsInBatterySaver => Kind == BackgroundKind.PeriodicSync;

    /// <summary>Whether a run of this work that couldn't push asks WorkManager to retry, rather than waiting for the next run.</summary>
    public bool RetriesFailures => Kind == BackgroundKind.Push;

    /// <summary>The work of <paramref name="kind"/>. Throws <see cref="ArgumentOutOfRangeException"/> for an unknown kind.</summary>
    public static BackgroundWork Of(BackgroundKind kind) =>
        Array.Find(All, work => work.Kind == kind) ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "No background work has this kind.");
}
