using Android.Content;
using Android.Content.PM;
using Android.Provider;
using AndroidX.Core.Content;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// Hands the downloaded APK to Android's installer through <see cref="UpdateFiles"/>, since Android refuses file URIs, and opens
/// the setting where the user allows the app to install apps.
/// </summary>
internal sealed class ApkInstaller(Context context) : IApkInstaller
{
    public string DownloadFolder { get; } = Path.Combine(context.CacheDir!.AbsolutePath, DownloadFolderName(context));

    // The one home of the folder's name is Resources/xml/shell_update_paths.xml, which exposes it to the provider.
    private static string DownloadFolderName(Context context)
    {
        using var paths = context.Resources!.GetXml(Resource.Xml.shell_update_paths);
        while (paths.Read())
        {
            if (paths.NodeType == System.Xml.XmlNodeType.Element && paths.Name == "cache-path")
            {
                var path = paths.GetAttribute("path", null);
                return string.IsNullOrWhiteSpace(path)
                    ? throw new InvalidOperationException("The cache-path element in shell_update_paths.xml has no path.")
                    : path.TrimEnd('/');
            }
        }

        throw new InvalidOperationException("shell_update_paths.xml has no cache-path element.");
    }

    public bool MayInstallApps => context.PackageManager!.CanRequestPackageInstalls();

    public void OpenInstallSetting()
    {
        var intent = new Intent(Settings.ActionManageUnknownAppSources, global::Android.Net.Uri.Parse("package:" + context.PackageName))
            .AddFlags(ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    public void Install(string apkPath)
    {
        var intent = new Intent(Intent.ActionView)
            .SetDataAndType(ContentUriFor(context, apkPath), "application/vnd.android.package-archive")
            .AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
        context.StartActivity(intent);
    }

    /// <summary>The content URI the installer reads the file at <paramref name="path"/> through. The file must be in the download folder.</summary>
    public static global::Android.Net.Uri ContentUriFor(Context context, string path) =>
        FileProvider.GetUriForFile(context, context.PackageName + UpdateFiles.AuthoritySuffix, new Java.IO.File(path))!;
}
