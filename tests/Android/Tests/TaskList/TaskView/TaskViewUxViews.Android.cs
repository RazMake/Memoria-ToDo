using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using AndroidX.Activity;
using AndroidX.RecyclerView.Widget;
using AndroidX.SwipeRefreshLayout.Widget;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

/// <summary>What the Task View UX tests share for finding views, touching the list and titles, and waiting for the screen to settle.</summary>
internal static class TaskViewViews
{
    public static IEnumerable<View> Descendants(View root)
    {
        yield return root;
        if (root is ViewGroup group)
        {
            for (var i = 0; i < group.ChildCount; i++)
            {
                foreach (var child in Descendants(group.GetChildAt(i)!))
                {
                    yield return child;
                }
            }
        }
    }

    /// <summary>The text of every text view under the view, joined by a space.</summary>
    public static string TextOf(View view) =>
        string.Join(" ", Descendants(view).OfType<TextView>().Select(text => text.Text));

    public static RecyclerView ListOf(global::Android.App.Activity activity)
    {
        var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
        return Assert.IsType<RecyclerView>(Enumerable.Range(0, refresh.ChildCount).Select(refresh.GetChildAt).First(child => child is RecyclerView));
    }

    /// <summary>The list's laid-out rows, top to bottom.</summary>
    public static IReadOnlyList<View> Rows(RecyclerView list) =>
        [.. Enumerable.Range(0, list.ChildCount).Select(list.GetChildAt).OfType<View>().OrderBy(row => row.Top)];

    public static IEnumerable<string> TaskTitles(RecyclerView list) =>
        Rows(list).SelectMany(Descendants).Where(view => view.Id == Resource.Id.tasklist_task_title).OfType<TextView>().Select(title => title.Text!);

    public static View RowTitled(RecyclerView list, string title) =>
        Rows(list).Single(row => Descendants(row).Any(view => view.Id == Resource.Id.tasklist_task_title && ((TextView)view).Text == title));

    public static TextView TitleIn(View row) =>
        Assert.IsAssignableFrom<TextView>(Descendants(row).Single(view => view.Id == Resource.Id.tasklist_task_title));

    public static View? Heading(RecyclerView list, string text) =>
        Rows(list).SelectMany(Descendants).FirstOrDefault(view => view.Id == Resource.Id.tasklist_group_heading && TextOf(view).Contains(text));

    /// <summary>The roots of every window the app has open, such as a popup or a bottom sheet, which hang beside the activity's own.</summary>
    public static IReadOnlyList<View> WindowRoots()
    {
        using var manager = Java.Lang.Class.ForName("android.view.WindowManagerGlobal")!;
        var global = manager.GetMethod("getInstance")!.Invoke(null)!;
        var names = JNIEnv.GetArray<string>(manager.GetMethod("getViewRootNames")!.Invoke(global)!.Handle) ?? [];
        var rootOf = manager.GetMethod("getRootView", Java.Lang.Class.FromType(typeof(Java.Lang.String)))!;
        return [.. names.Select(name => rootOf.Invoke(global, new Java.Lang.String(name))).OfType<Java.Lang.Object>().Select(root => root.JavaCast<View>())];
    }

    public static IEnumerable<View> InAnyWindow(int id) =>
        WindowRoots().SelectMany(Descendants).Where(view => view.Id == id);

    /// <summary>
    /// Completes when the condition holds: at once when it already does, otherwise after the first draw or layout the screen makes by itself
    /// that finds it true, so a test waits for the screen, never for time and never by forcing frames. Call it on the main thread. It
    /// stops listening when it completes and when it times out.
    /// </summary>
    public static async Task WhenDrawn(View view, Func<bool> condition)
    {
        if (condition())
        {
            return;
        }

        var watcher = new Drawn(condition);
        view.ViewTreeObserver!.AddOnPreDrawListener(watcher);
        view.ViewTreeObserver!.AddOnGlobalLayoutListener(watcher);
        try
        {
            await watcher.Done.WaitAsync(TestWait.ForSignal);
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var observer = view.ViewTreeObserver!;
                if (observer.IsAlive)
                {
                    observer.RemoveOnPreDrawListener(watcher);
                    observer.RemoveOnGlobalLayoutListener(watcher);
                }
            });
        }
    }

    private sealed class Drawn(Func<bool> condition) : Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener, ViewTreeObserver.IOnGlobalLayoutListener
    {
        private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Done => _done.Task;

        public bool OnPreDraw()
        {
            Check();
            return true;
        }

        public void OnGlobalLayout() => Check();

        private void Check()
        {
            if (condition())
            {
                _done.TrySetResult();
            }
        }
    }

    /// <summary>Sends a press at <paramref name="x"/>, <paramref name="y"/> to the target and returns what <see cref="MoveTo"/> and <see cref="Release"/> continue from.</summary>
    public static (long Start, float X, float Y) Press(View target, float x, float y)
    {
        var start = SystemClock.UptimeMillis();
        using var down = MotionEvent.Obtain(start, start, MotionEventActions.Down, x, y, 0);
        target.DispatchTouchEvent(down);
        return (start, x, y);
    }

    public static void MoveTo(View target, (long Start, float X, float Y) press, float toX, float toY)
    {
        const int Steps = 12;
        for (var step = 1; step <= Steps; step++)
        {
            var time = press.Start + step * 10;
            using var move = MotionEvent.Obtain(press.Start, time, MotionEventActions.Move,
                press.X + (toX - press.X) * step / Steps, press.Y + (toY - press.Y) * step / Steps, 0);
            target.DispatchTouchEvent(move);
        }
    }

    public static void Release(View target, (long Start, float X, float Y) press, float x, float y)
    {
        using var up = MotionEvent.Obtain(press.Start, press.Start + 200, MotionEventActions.Up, x, y, 0);
        target.DispatchTouchEvent(up);
    }

    /// <summary>A view's position in the list's own coordinates.</summary>
    public static (float X, float Y) Center(View row) => (row.Left + row.Width / 2f, row.Top + row.Height / 2f);

    /// <summary>The offset of a title's character, as a point inside the view, on the line that shows it.</summary>
    public static (float X, float Y) TitlePoint(TextView title, int offset)
    {
        var layout = Assert.IsAssignableFrom<global::Android.Text.Layout>(title.Layout);
        var line = layout.GetLineForOffset(offset);
        var x = layout.GetPrimaryHorizontal(offset) + title.TotalPaddingLeft - title.ScrollX;
        var y = (layout.GetLineTop(line) + layout.GetLineBottom(line)) / 2f + title.TotalPaddingTop - title.ScrollY;
        return (x, y);
    }

    public static void TapTitle(TextView title, int offset)
    {
        var (x, y) = TitlePoint(title, offset);
        var time = SystemClock.UptimeMillis();
        using var down = MotionEvent.Obtain(time, time, MotionEventActions.Down, x, y, 0);
        using var up = MotionEvent.Obtain(time, time, MotionEventActions.Up, x, y, 0);
        title.DispatchTouchEvent(down);
        title.DispatchTouchEvent(up);
    }

    /// <summary>
    /// Presses the middle of <paramref name="text"/> where the title first shows it, holds until <paramref name="held"/> completes, then
    /// lifts the finger, so Android's own long-press timing runs. The touches go through the activity's own touch dispatch, in window
    /// coordinates, so they pass the pull-down layout, the list and its row to the title as a finger's do. <paramref name="held"/> starts
    /// on the main thread just before the press and completes when the long press has had its effect, such as a selection or a card; a
    /// test fails when it doesn't.
    /// </summary>
    public static async Task LongPressTitleAsync(global::Android.App.Activity activity, TextView title, string text, Func<Task> held)
    {
        Task signal = Task.CompletedTask;
        (float X, float Y) point = default;
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            point = MiddleOf(title, text);
            signal = held();
            Touch(activity, title, point, MotionEventActions.Down);
        });
        try
        {
            await signal;
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => Touch(activity, title, point, MotionEventActions.Up));
        }
    }

    // Android measures a mention's chip as a whole and places any offset inside it at the chip's end, so only the middle of a piece of
    // text is surely inside it.
    private static (float X, float Y) MiddleOf(TextView title, string text)
    {
        var start = title.Text!.IndexOf(text, StringComparison.Ordinal);
        Assert.True(start >= 0, $"The title shows \"{text}\".");
        var (from, y) = TitlePoint(title, start);
        var (to, _) = TitlePoint(title, start + text.Length);
        return ((from + to) / 2, y);
    }

    private static void Touch(global::Android.App.Activity activity, TextView title, (float X, float Y) point, MotionEventActions action)
    {
        var (x, y) = point;
        var place = new int[2];
        title.GetLocationInWindow(place);
        var time = SystemClock.UptimeMillis();
        using var touch = MotionEvent.Obtain(time, time, action, place[0] + x, place[1] + y, 0);
        activity.DispatchTouchEvent(touch);
    }

    /// <summary>Stops and starts the activity again, as Edit opening in front of Task View and closing does, keeping the same screen, list, and model.</summary>
    public static void StopAndStart(global::Android.App.Activity activity)
    {
        using var instrumentation = new global::Android.App.Instrumentation();
        instrumentation.CallActivityOnStop(activity);
        instrumentation.CallActivityOnStart(activity);
    }

    public static void Back(View root)
    {
        // View key events bypass predictive Back; use the dialog's in-process dispatcher.
        var owner = ViewTreeOnBackPressedDispatcherOwner.Get(root);
        Assert.NotNull(owner);
        owner.OnBackPressedDispatcher.OnBackPressed();
    }

    public static async Task BackAndWaitForDismissalAsync(View root)
    {
        var detached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnDetached(object? sender, EventArgs args) => detached.TrySetResult();

        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                Assert.True(root.IsAttachedToWindow, "Back closes an open window.");
                root.ViewDetachedFromWindow += OnDetached;
                Back(root);
            });
            await detached.Task.WaitAsync(TestWait.ForSignal);
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => root.ViewDetachedFromWindow -= OnDetached);
        }
    }

    public static int ColorOf(View view) => Assert.IsType<ColorDrawable>(view.Background).Color.ToArgb();
}
