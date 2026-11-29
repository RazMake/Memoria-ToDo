using Android.App;
using Android.Content;
using Android.OS;
using Xunit;
using NativeActivity = Android.App.Activity;
using NativeApplication = Android.App.Application;
using NativeView = Android.Views.View;

namespace Memoria.ToDo.Android.DeviceHost;

[CollectionDefinition(NativeScreenCollection.Name, DisableParallelization = true)]
public sealed class NativeScreenCollection
{
    public const string Name = "Android screens";
}

internal sealed class NativeScreen<TActivity> : Java.Lang.Object, NativeApplication.IActivityLifecycleCallbacks, IAsyncDisposable
    where TActivity : NativeActivity
{
    private readonly TaskCompletionSource<TActivity> _resumed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource _destroyed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private TaskCompletionSource<TActivity>? _recreated;
    private readonly NativeApplication _application = Assert.IsAssignableFrom<NativeApplication>(NativeApplication.Context);
    private TActivity? _activity;

    public static async Task<NativeScreen<TActivity>> ShowAsync()
    {
        var screen = new NativeScreen<TActivity>();
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                screen._application.RegisterActivityLifecycleCallbacks(screen);
                screen._application.StartActivity(new Intent(screen._application, typeof(TActivity)).AddFlags(ActivityFlags.NewTask));
            });
            await screen._resumed.Task.WaitAsync(TimeSpan.FromSeconds(30));
            return screen;
        }
        catch
        {
            await screen.DisposeAsync();
            throw;
        }
    }

    /// <summary>Runs the check on the main thread once it has run all the work already queued, such as a posted click and the render it causes.</summary>
    public async Task CheckAsync(Action<TActivity> check)
    {
        await WaitForIdleMainThreadAsync();
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            var activity = _activity ?? throw new InvalidOperationException("The native screen has not opened.");
            var content = Assert.IsAssignableFrom<NativeView>(activity.FindViewById(global::Android.Resource.Id.Content));
            content.Measure(NativeView.MeasureSpec.MakeMeasureSpec(800, global::Android.Views.MeasureSpecMode.Exactly),
                NativeView.MeasureSpec.MakeMeasureSpec(1280, global::Android.Views.MeasureSpecMode.Exactly));
            content.Layout(0, 0, content.MeasuredWidth, content.MeasuredHeight);
            check(activity);
        });
    }

    // The handler is added from inside a main-thread message: a looper blocked waiting skips idle handlers added from another thread.
    private static async Task WaitForIdleMainThreadAsync()
    {
        var idle = new IdleSignal();
        await MainThread.InvokeOnMainThreadAsync(() => Looper.MyQueue()!.AddIdleHandler(idle));
        await idle.Reached.WaitAsync(TimeSpan.FromSeconds(30));
    }

    private sealed class IdleSignal : Java.Lang.Object, MessageQueue.IIdleHandler
    {
        private readonly TaskCompletionSource _reached = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task Reached => _reached.Task;

        public bool QueueIdle()
        {
            _reached.TrySetResult();
            return false;
        }
    }

    public async Task RecreateAsync()
    {
        var resumed = new TaskCompletionSource<TActivity>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                var activity = _activity ?? throw new InvalidOperationException("The native screen has not opened.");
                if (_recreated is not null)
                {
                    throw new InvalidOperationException("The native screen is already being recreated.");
                }

                _recreated = resumed;
                activity.Recreate();
            });
            await resumed.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (ReferenceEquals(_recreated, resumed))
                {
                    _recreated = null;
                }
            });
        }
    }

    /// <summary>Closes the screen as Back does, and returns once Android destroyed it, after it stopped.</summary>
    public async Task FinishAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(() => (_activity ?? throw new InvalidOperationException("The native screen has not opened.")).Finish());
        await _destroyed.Task.WaitAsync(TimeSpan.FromSeconds(30));
    }

    /// <summary>Finishes the screen when it is still open, waits until Android destroyed it so no live screen reaches the next test, and stops listening.</summary>
    public async ValueTask DisposeAsync()
    {
        try
        {
            var destroyed = Task.CompletedTask;
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (_activity is not null && !_destroyed.Task.IsCompleted)
                {
                    _activity.Finish();
                    destroyed = _destroyed.Task;
                }
            });
            await destroyed.WaitAsync(TimeSpan.FromSeconds(30));
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() => _application.UnregisterActivityLifecycleCallbacks(this));
            Dispose();
        }
    }

    // The screen tracks only the activity it started and, while RecreateAsync waits, that activity's new instance.
    public void OnActivityCreated(NativeActivity activity, Bundle? savedInstanceState)
    {
        if (activity is TActivity screen && (_activity is null || _recreated is not null))
        {
            _activity = screen;
            _destroyed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }
    public void OnActivityResumed(NativeActivity activity)
    {
        if (activity is TActivity screen && ReferenceEquals(screen, _activity))
        {
            _resumed.TrySetResult(screen);
            _recreated?.TrySetResult(screen);
        }
    }
    public void OnActivityDestroyed(NativeActivity activity)
    {
        if (ReferenceEquals(activity, _activity))
        {
            _destroyed.TrySetResult();
        }
    }
    public void OnActivityPaused(NativeActivity activity) { }
    public void OnActivitySaveInstanceState(NativeActivity activity, Bundle outState) { }
    public void OnActivityStarted(NativeActivity activity) { }
    public void OnActivityStopped(NativeActivity activity) { }
}
