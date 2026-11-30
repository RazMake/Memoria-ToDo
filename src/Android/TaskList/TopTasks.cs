using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Makes the widget's top tasks.</summary>
public static class TopTasks
{
    /// <summary>
    /// Reads the open tasks from <paramref name="tasks"/>, and their mentions' text from <paramref name="contacts"/>.
    /// Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static ITopTasks Create(ITasks tasks, IContacts contacts, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(logger);
        return new OpenTopTasks(tasks, contacts, logger);
    }
}
