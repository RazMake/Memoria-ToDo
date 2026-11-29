namespace Memoria.ToDo.Android.TaskList;

/// <summary>Task View. See docs/architecture/android/task-list.md, "Public interface".</summary>
public interface ITaskViewScreen
{
    bool ResolveSwipesLeft { get; set; }
    /// <summary>Opens Task View in front of the app's other screens.</summary>
    void Show();
}
