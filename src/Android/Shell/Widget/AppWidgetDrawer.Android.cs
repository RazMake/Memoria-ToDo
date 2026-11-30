using Android.Appwidget;
using Android.Content;
using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Sends the widget's drawing to every copy of it on the home screens.</summary>
internal sealed class AppWidgetDrawer(Context context) : IWidgetDrawer
{
    public void Draw(IReadOnlyList<TopTask> tasks)
    {
        var manager = AppWidgetManager.GetInstance(context)!;
        var ids = manager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(TaskWidget))))!;
        if (ids.Length > 0) manager.UpdateAppWidget(ids, WidgetViews.Build(context, tasks));
    }
}
