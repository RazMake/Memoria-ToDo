using Memoria.ToDo.Android.TaskList;

namespace Memoria.ToDo.Android.Shell;

/// <summary>Stands in for Android's installer and widget where there are none, such as on the PC: nothing is drawn, and nothing can be installed.</summary>
internal sealed class NotOnAndroid : IApkInstaller, IWidgetDrawer
{
    public static NotOnAndroid Instance { get; } = new();

    public string DownloadFolder => Path.Combine(Path.GetTempPath(), "memoria-todo-updates");

    public bool MayInstallApps => false;

    public void OpenInstallSetting()
    {
    }

    public void Install(string apkPath) => throw new PlatformNotSupportedException("Only Android installs the app's updates.");

    public void Draw(IReadOnlyList<TopTask> tasks)
    {
    }
}
