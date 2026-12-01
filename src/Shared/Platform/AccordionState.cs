namespace Memoria.ToDo.Shared.Platform;

/// <summary>
/// Which of a fixed number of sections is open: exactly one always is, the first at first. Selecting the open one
/// changes nothing, and no section can be closed on its own.
/// </summary>
public sealed class AccordionState
{
    private readonly int _count;

    /// <summary>Throws <see cref="ArgumentOutOfRangeException"/> when <paramref name="count"/> is less than 1.</summary>
    public AccordionState(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        _count = count;
    }

    /// <summary>The index of the open section.</summary>
    public int Open { get; private set; }

    /// <summary>
    /// Opens the section and closes the open one. Returns false, changing nothing, when it's the open one.
    /// Throws <see cref="ArgumentOutOfRangeException"/> for an index outside the sections.
    /// </summary>
    public bool Select(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _count);
        if (index == Open)
        {
            return false;
        }

        Open = index;
        return true;
    }
}
