using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Makes the Add screen.</summary>
public static class AddScreen
{
    /// <summary>
    /// Prepares Add: its activity edits a task draft through <paramref name="tasks"/>, offers <paramref name="contacts"/> in its "@" list
    /// and shows their mentions as chips, colors tags with <paramref name="tagColors"/>, and stamps dates with <paramref name="time"/>.
    /// Its <see cref="IAddScreen.Show"/> asks <paramref name="screens"/> to open Add's activity. Throws <see cref="ArgumentNullException"/>
    /// when an argument is null.
    /// </summary>
    public static IAddScreen Create(ITasks tasks, IContacts contacts, ITagColors tagColors, TimeProvider time, IScreenOpener screens, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        AddActivityServices.Current.Set(new AddDependencies(tasks, contacts, tagColors, time, logger));
        return new OpeningAddScreen(screens);
    }
}
