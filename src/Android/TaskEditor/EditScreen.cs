using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.TaskEditor;

public static class EditScreen
{
    public static IEditScreen Create(ITasks tasks, IContacts contacts, ITagColors tagColors, TimeProvider time, IScreenOpener screens, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        var screen = new OpeningEditScreen(screens, new(tasks, contacts, tagColors, time, logger));
        EditActivityServices.Current.Set(screen);
        return screen;
    }
}

internal sealed class OpeningEditScreen(IScreenOpener screens, AddDependencies dependencies) : IEditScreen
{
    public AddDependencies Dependencies { get; } = dependencies;
    public DiscardedEdit? Pending { get; private set; }
    public event EventHandler<DiscardedEdit>? Discarded;

    public void Show(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        Show(new DiscardedEdit(task, new(task.Id, task.Title, task.Description, task.Tags)));
    }

    public void Show(DiscardedEdit discarded)
    {
        ArgumentNullException.ThrowIfNull(discarded);
        Pending = discarded;
        screens.Open(EditActivityName.Value);
    }

    public void Report(DiscardedEdit? discarded)
    {
        Pending = null;
        if (discarded is not null)
        {
            Discarded?.Invoke(this, discarded);
        }
    }
}

internal static class EditActivityServices
{
    public static ScreenServices<OpeningEditScreen> Current { get; } = new();
}

internal static class EditActivityName
{
    public const string Value = "memoria.todo.taskeditor.EditActivity";
}
