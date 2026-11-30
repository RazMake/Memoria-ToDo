namespace Memoria.ToDo.Android.TaskList;

/// <summary>Task View. See docs/architecture/android/task-list.md, "Public interface".</summary>
public interface ITaskViewScreen
{
    bool ResolveSwipesLeft { get; set; }
    /// <summary>Opens Task View in front of the app's other screens.</summary>
    void Show();

    /// <summary>
    /// Opens Task View with the task expanded and scrolled into view, clearing the search and the tag filter when they hide it,
    /// and showing resolved tasks when it's resolved. A task that no longer exists opens the list with the missing-task message.
    /// Throws <see cref="ArgumentException"/> when <paramref name="taskId"/> is null or empty.
    /// </summary>
    void Show(string taskId);

    /// <summary>
    /// Shows <paramref name="banner"/> at the top of Task View in place of the one shown, or removes it when null. It stays across
    /// Task View's closing and opening until replaced. Callable from any thread.
    /// </summary>
    void ShowBanner(TaskViewBanner? banner);
}
