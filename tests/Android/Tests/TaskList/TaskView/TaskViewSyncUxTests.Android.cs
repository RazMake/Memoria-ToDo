using Android.Views;
using AndroidX.SwipeRefreshLayout.Widget;
using Memoria.ToDo.Android.DeviceHost;
using Memoria.ToDo.Shared.Sync;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests.TaskView;

[UX("TaskView"), Collection(NativeScreenCollection.Name)]
public sealed class TaskViewSyncUxTests
{
    [Fact]
    public async Task pulls_the_list_down_to_sync_and_hides_the_spinner_when_the_pass_ends()
    {
        var services = new TaskViewTestServices();
        var pass = new TaskCompletionSource<ISyncStatus>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        services.Sync.SyncOperation = _ =>
        {
            started.TrySetResult();
            return pass.Task;
        };
        await MainThread.InvokeOnMainThreadAsync(() => services.Screen());
        await using var screen = await NativeScreen<TaskViewActivity>.ShowAsync();
        var drawing = new RefreshDrawing();
        var start = 0L;
        var x = 0f;
        await screen.CheckAsync(activity =>
        {
            var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
            Assert.False(refresh.Refreshing);
            drawing.Watch(refresh);
            start = global::Android.OS.SystemClock.UptimeMillis();
            x = refresh.Width / 2f;
            refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start, MotionEventActions.Down, x, 10, 0));
        });

        // Let the main thread run the spinner reset that touch-down posts on an empty list.
        // Sending the whole gesture in one turn lets that reset cancel the animation that starts sync.
        await screen.CheckAsync(activity =>
        {
            var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
            for (var step = 1; step <= 20; step++)
            {
                refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start + step * 10, MotionEventActions.Move, x, 10 + step * 40, 0));
            }

            refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start + 300, MotionEventActions.Up, x, 810, 0));
            Assert.True(refresh.Refreshing, "The pull-down gesture did not start the refresh spinner.");
        });

        await Reached(started.Task, "the pull starting a sync pass", screen, services, drawing);
        await screen.CheckAsync(activity =>
        {
            var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
            Assert.Equal(1, services.Sync.SyncCount);
            Assert.True(refresh.Refreshing);
            drawing.WaitForHidden();
        });

        pass.SetResult(services.Sync.Status);

        await Reached(drawing.Hidden, "a draw finding the spinner hidden after the pass", screen, services, drawing);
    }

    private static async Task Reached(Task signal, string stage, NativeScreen<TaskViewActivity> screen,
        TaskViewTestServices services, RefreshDrawing drawing)
    {
        try
        {
            await signal.WaitAsync(TestWait.ForSignal);
        }
        catch (TimeoutException timeout)
        {
            string? state = null;
            try
            {
                await screen.CheckAsync(activity =>
                {
                    var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
                    state = $"Refreshing={refresh.Refreshing}, SyncCount={services.Sync.SyncCount}, " +
                        $"Draws={drawing.DrawCount}, Shown={refresh.IsShown}, WindowVisibility={refresh.WindowVisibility}";
                });
            }
            catch (Exception failure) when (failure is TimeoutException or InvalidOperationException or Xunit.Sdk.XunitException)
            {
                throw new TimeoutException($"Timed out waiting for {stage}; collecting screen state also failed.",
                    new AggregateException(timeout, failure));
            }
            throw new TimeoutException($"Timed out waiting for {stage}. {state}", timeout);
        }
    }

    // Counts real draws from the gesture onward; only a draw after the pass starts can complete the hidden-spinner signal.
    private sealed class RefreshDrawing : Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener
    {
        private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SwipeRefreshLayout? _refresh;
        private bool _waitForHidden;

        public Task Hidden => _done.Task;
        public int DrawCount { get; private set; }

        public void Watch(SwipeRefreshLayout refresh)
        {
            _refresh = refresh;
            refresh.ViewTreeObserver!.AddOnPreDrawListener(this);
        }

        public void WaitForHidden() => _waitForHidden = true;

        public bool OnPreDraw()
        {
            DrawCount++;
            if (_waitForHidden && _refresh is { Refreshing: false } refresh)
            {
                refresh.ViewTreeObserver!.RemoveOnPreDrawListener(this);
                _done.TrySetResult();
            }

            return true;
        }
    }
}
