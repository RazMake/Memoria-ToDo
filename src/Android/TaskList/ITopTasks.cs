namespace Memoria.ToDo.Android.TaskList;

/// <summary>An open task as the widget shows it: its ID, and its title as plain text, with its mentions' current text.</summary>
public sealed record TopTask(string Id, string Title);

/// <summary>The open tasks in rank order, for the home-screen widget.</summary>
public interface ITopTasks
{
    /// <summary>
    /// The first <paramref name="count"/> open tasks in rank order, or fewer. Throws <see cref="ArgumentOutOfRangeException"/>
    /// when count isn't positive, and the store's exception when the tasks can't be read.
    /// </summary>
    IReadOnlyList<TopTask> First(int count);

    /// <summary>Raised, on any thread, after the tasks or the contacts change.</summary>
    event EventHandler? Changed;
}
