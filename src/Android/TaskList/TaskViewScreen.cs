using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Makes Task View.</summary>
public static class TaskViewScreen
{
    /// <summary>
    /// Prepares Task View with local tasks, ordering, rendering and editor ports.
    /// Its <see cref="ITaskViewScreen.Show"/> asks <paramref name="screens"/> to open Task View's
    /// activity, its floating button calls <paramref name="add"/>'s Show, and its Settings item and status line call
    /// <paramref name="openSettings"/>. Pulling the list down runs a sync through <paramref name="sync"/>, and
    /// the status line shows its status. Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static ITaskViewScreen Create(ITasks tasks, ITagOrder tagOrder, ITagColors tagColors,
        Func<IDescriptionWebView> webViews, IDefaultBrowser browser, IAddScreen add, IEditScreen edit,
        ISyncService sync, Action openSettings, TimeProvider time, IScreenOpener screens, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(tagOrder);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(webViews);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(openSettings);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        var model = new TaskViewModel(tasks, tagOrder, webViews, browser, edit, time, logger);
        TaskViewServices.Current.Set(new TaskViewActions(add, openSettings, model, tagColors, new TaskViewSync(sync, openSettings, logger)));
        return new OpeningTaskViewScreen(screens, model);
    }
}
