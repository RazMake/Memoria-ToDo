using Android.App;
using Android.Content;
using Android.Widget;
using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Builds what Android draws for the widget: the open tasks as rows, the rest of the five rows gone, and the Add button always there. Each tap starts the entry screen.</summary>
internal static class WidgetViews
{
    private static readonly int[] RowIds =
    [
        Resource.Id.shell_widget_row_1, Resource.Id.shell_widget_row_2, Resource.Id.shell_widget_row_3,
        Resource.Id.shell_widget_row_4, Resource.Id.shell_widget_row_5,
    ];

    public static RemoteViews Build(Context context, IReadOnlyList<TopTask> tasks)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.shell_widget);
        views.SetOnClickPendingIntent(Resource.Id.shell_widget_add, Tap(context, requestCode: 0, WidgetActionName.Add, taskId: null));
        for (var row = 0; row < RowIds.Length; row++)
        {
            if (row >= tasks.Count)
            {
                views.SetViewVisibility(RowIds[row], global::Android.Views.ViewStates.Gone);
                continue;
            }

            views.SetTextViewText(RowIds[row], tasks[row].Title);
            views.SetViewVisibility(RowIds[row], global::Android.Views.ViewStates.Visible);
            views.SetOnClickPendingIntent(RowIds[row], Tap(context, requestCode: row + 1, WidgetActionName.OpenTask, tasks[row].Id));
        }

        return views;
    }

    // Each tap has its own request code, so Android keeps one pending intent for each and updates its task ID.
    private static PendingIntent Tap(Context context, int requestCode, string action, string? taskId)
    {
        var intent = new Intent(context, typeof(EntryActivity)).SetAction(action);
        if (taskId is not null) intent.PutExtra(WidgetActionName.TaskIdExtra, taskId);
        return PendingIntent.GetActivity(context, requestCode, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable)!;
    }
}
