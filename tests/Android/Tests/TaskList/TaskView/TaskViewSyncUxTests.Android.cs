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
        var spinnerHidden = new SpinnerHidden();
        await screen.CheckAsync(activity =>
        {
            var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
            Assert.False(refresh.Refreshing);
            var start = global::Android.OS.SystemClock.UptimeMillis();
            var x = refresh.Width / 2f;
            refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start, MotionEventActions.Down, x, 10, 0));
            for (var step = 1; step <= 20; step++)
            {
                refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start + step * 10, MotionEventActions.Move, x, 10 + step * 40, 0));
            }

            refresh.DispatchTouchEvent(MotionEvent.Obtain(start, start + 300, MotionEventActions.Up, x, 810, 0));
        });

        await started.Task.WaitAsync(TestWait.ForSignal);
        await screen.CheckAsync(activity =>
        {
            var refresh = Assert.IsType<SwipeRefreshLayout>(activity.FindViewById(Resource.Id.tasklist_refresh));
            Assert.Equal(1, services.Sync.SyncCount);
            Assert.True(refresh.Refreshing);
            spinnerHidden.Watch(refresh);
        });

        pass.SetResult(services.Sync.Status);

        await spinnerHidden.Done.WaitAsync(TestWait.ForSignal);
    }

    // Completes when a draw finds the spinner hidden, which the screen does when the pass ends. Watching starts once the pass is running and the spinner shows, so a draw before the pull can't count.
    private sealed class SpinnerHidden : Java.Lang.Object, ViewTreeObserver.IOnPreDrawListener
    {
        private readonly TaskCompletionSource _done = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SwipeRefreshLayout? _refresh;

        public Task Done => _done.Task;

        public void Watch(SwipeRefreshLayout refresh)
        {
            _refresh = refresh;
            refresh.ViewTreeObserver!.AddOnPreDrawListener(this);
        }

        public bool OnPreDraw()
        {
            if (_refresh is { Refreshing: false } refresh)
            {
                refresh.ViewTreeObserver!.RemoveOnPreDrawListener(this);
                _done.TrySetResult();
            }

            return true;
        }
    }
}
