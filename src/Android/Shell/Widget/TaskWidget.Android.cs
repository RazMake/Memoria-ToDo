using Android.App;
using Android.Appwidget;
using Android.Content;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// The home-screen widget Android adds from its picker. Android's own update timer is off, since Shell redraws it whenever the
/// top tasks or setup change; Android asks only when it adds the widget or restarts, which draws it again here. Android finds it
/// by its registered name, which must not change, since it stays stored with each widget on a home screen.
/// </summary>
[BroadcastReceiver(Name = "memoria.todo.shell.TaskWidget", Label = "@string/shell_widget_label", Exported = true)]
[IntentFilter(["android.appwidget.action.APPWIDGET_UPDATE"])]
[MetaData("android.appwidget.provider", Resource = "@xml/shell_widget_info")]
internal sealed class TaskWidget : AppWidgetProvider
{
    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds) =>
        WidgetServices.Current.Get().Redraw();
}
