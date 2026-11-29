using Android.App;

namespace Memoria.ToDo.Android.Shell;

public static partial class AppEntry
{
    static partial void WatchScreens() =>
        ScreenLifecycle.RegisterOnce(Application.Context as Application ?? throw new InvalidOperationException("The app has no Application."));
}
