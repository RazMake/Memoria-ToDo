namespace Memoria.ToDo.Android.Shell;

/// <summary>The fixed names the home-screen widget's taps start the entry screen with, and the one extra a task's tap carries.</summary>
internal static class WidgetActionName
{
    public const string Add = "memoria.todo.shell.action.WIDGET_ADD";
    public const string OpenTask = "memoria.todo.shell.action.WIDGET_OPEN_TASK";

    /// <summary>The name of the extra that holds the tapped task's ID.</summary>
    public const string TaskIdExtra = "memoria.todo.shell.extra.TASK_ID";
}
