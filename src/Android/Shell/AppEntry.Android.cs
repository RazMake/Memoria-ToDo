using Android.App;
using Android.OS;

namespace Memoria.ToDo.Android.Shell;

public static partial class AppEntry
{
    static partial void WatchScreens() =>
        ScreenLifecycle.RegisterOnce(Application.Context as Application ?? throw new InvalidOperationException("The app has no Application."));

    static partial void UseAndroidBackground(ref IWorkScheduler scheduler, ref IPowerState power)
    {
        scheduler = new WorkManagerScheduler();
        power = new BatterySaverState();
    }

    static partial void UseAndroidInstallerAndWidget(ref IApkInstaller installer, ref IWidgetDrawer drawer)
    {
        installer = new ApkInstaller(Application.Context);
        drawer = new AppWidgetDrawer(Application.Context);
    }

    static partial void UseAndroidMainThread(ref Action<Action> post)
    {
        var handler = new Handler(Looper.MainLooper!);
        post = action => handler.Post(action);
    }
}
