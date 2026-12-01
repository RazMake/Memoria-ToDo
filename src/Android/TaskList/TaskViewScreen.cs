using Memoria.ToDo.Android.Platform;
using Memoria.ToDo.Android.TaskEditor;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Shared.Tasks;

namespace Memoria.ToDo.Android.TaskList;

/// <summary>Makes Task View.</summary>
public static class TaskViewScreen
{
    /// <summary>
    /// Prepares Task View with local tasks, ordering, rendering and editor ports.
    /// Its <see cref="ITaskViewScreen.Show()"/> asks <paramref name="screens"/> to open Task View's
    /// activity, its floating button calls <paramref name="add"/>'s Show, and its Settings item and status line call
    /// <paramref name="openSettings"/>. Pulling the list down runs a sync through <paramref name="sync"/>, and
    /// the status line shows its status. Mentions show their contact's current text from <paramref name="contacts"/>, the search box
    /// offers contacts by alias, and search words that name a contact match the tasks that mention it. A tapped image of the clone opens
    /// full screen in a web view from <paramref name="imageViews"/>, which fills its space and zooms by pinching.
    /// Throws <see cref="ArgumentNullException"/> when an argument is null.
    /// </summary>
    public static ITaskViewScreen Create(ITasks tasks, IContacts contacts, ITagOrder tagOrder, ITagColors tagColors,
        Func<IDescriptionWebView> webViews, Func<IDescriptionWebView> imageViews, IDefaultBrowser browser, IAddScreen add, IEditScreen edit,
        ISyncService sync, Action openSettings, TimeProvider time, IScreenOpener screens, Serilog.ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(tasks);
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(tagOrder);
        ArgumentNullException.ThrowIfNull(tagColors);
        ArgumentNullException.ThrowIfNull(webViews);
        ArgumentNullException.ThrowIfNull(imageViews);
        ArgumentNullException.ThrowIfNull(browser);
        ArgumentNullException.ThrowIfNull(edit);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(sync);
        ArgumentNullException.ThrowIfNull(openSettings);
        ArgumentNullException.ThrowIfNull(screens);
        ArgumentNullException.ThrowIfNull(logger);
        var model = new TaskViewModel(tasks, contacts, tagOrder, webViews, imageViews, browser, edit, time, logger);
        TaskViewServices.Current.Set(new TaskViewActions(
            add, openSettings, model, tagColors, new TaskViewSync(sync, openSettings, logger), contacts, logger));
        return new OpeningTaskViewScreen(screens, model);
    }
}
