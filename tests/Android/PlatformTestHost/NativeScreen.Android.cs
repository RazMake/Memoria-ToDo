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

    public Task CheckAsync(Action<TActivity> check) => MainThread.InvokeOnMainThreadAsync(() =>
    {
        var activity = _activity ?? throw new InvalidOperationException("The native screen has not opened.");
        var content = Assert.IsAssignableFrom<NativeView>(activity.FindViewById(global::Android.Resource.Id.Content));
        content.Measure(NativeView.MeasureSpec.MakeMeasureSpec(800, global::Android.Views.MeasureSpecMode.Exactly),
            NativeView.MeasureSpec.MakeMeasureSpec(1280, global::Android.Views.MeasureSpecMode.Exactly));
        content.Layout(0, 0, content.MeasuredWidth, content.MeasuredHeight);
        check(activity);
    });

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

    public async ValueTask DisposeAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            _activity?.Finish();
            _application.UnregisterActivityLifecycleCallbacks(this);
        });
        Dispose();
    }

    public void OnActivityCreated(NativeActivity activity, Bundle? savedInstanceState)
    {
        if (activity is TActivity screen)
        {
            _activity = screen;
            _destroyed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }
    public void OnActivityResumed(NativeActivity activity)
    {
        if (activity is TActivity screen)
        {
            _resumed.TrySetResult(screen);
            _recreated?.TrySetResult(screen);
        }
    }
    public void OnActivityDestroyed(NativeActivity activity) { if (activity is TActivity) _destroyed.TrySetResult(); }
    public void OnActivityPaused(NativeActivity activity) { }
    public void OnActivitySaveInstanceState(NativeActivity activity, Bundle outState) { }
    public void OnActivityStarted(NativeActivity activity) { }
    public void OnActivityStopped(NativeActivity activity) { }
}
