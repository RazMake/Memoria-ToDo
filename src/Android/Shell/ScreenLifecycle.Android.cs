using Android.App;
using Android.OS;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Tells Shell when one of the app's screens starts, stops, resumes and pauses, through Android's activity lifecycle callbacks.</summary>
internal sealed class ScreenLifecycle : Java.Lang.Object, Application.IActivityLifecycleCallbacks
{
    private static bool _registered;

    /// <summary>
    /// Registers once for the app's process. Shell has no Application of its own, so <see cref="AppEntry"/> passes the
    /// process's when the composition root connects it, before Android opens any screen.
    /// </summary>
    public static void RegisterOnce(Application application)
    {
        if (_registered)
        {
            return;
        }

        _registered = true;
        application.RegisterActivityLifecycleCallbacks(new ScreenLifecycle());
    }

    public void OnActivityStarted(Activity activity) => EntryServices.Current.Get().ScreenStarted(ScreenName(activity));

    public void OnActivityStopped(Activity activity) =>
        EntryServices.Current.Get().ScreenStopped(ScreenName(activity), activity.IsChangingConfigurations);

    private static string ScreenName(Activity activity) => activity.Class.Name;

    public void OnActivityCreated(Activity activity, Bundle? savedInstanceState)
    {
    }

    public void OnActivityDestroyed(Activity activity)
    {
    }

    public void OnActivityPaused(Activity activity) => EntryServices.Current.Get().ScreenPaused(ScreenName(activity));

    public void OnActivityResumed(Activity activity) => EntryServices.Current.Get().ScreenResumed(ScreenName(activity));

    public void OnActivitySaveInstanceState(Activity activity, Bundle outState)
    {
    }
}
