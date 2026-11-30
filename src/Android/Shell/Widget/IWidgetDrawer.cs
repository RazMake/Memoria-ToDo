using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Android's side of the home-screen widget: it draws the open tasks as rows beside the Add button, which is always there.</summary>
internal interface IWidgetDrawer
{
    /// <summary>Draws <paramref name="tasks"/>, in order, as the widget's rows. An empty list draws only the Add button.</summary>
    void Draw(IReadOnlyList<TopTask> tasks);
}
