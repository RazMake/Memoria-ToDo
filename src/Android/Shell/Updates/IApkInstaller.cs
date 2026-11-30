namespace Memoria.ToDo.Android.Shell;

/// <summary>Android's side of installing an update: where the APK is downloaded to, the permission to install apps, and the handoff to the installer.</summary>
internal interface IApkInstaller
{
    /// <summary>The full path of the folder the APK is downloaded into.</summary>
    string DownloadFolder { get; }

    /// <summary>Whether the user has allowed the app to install apps.</summary>
    bool MayInstallApps { get; }

    /// <summary>Opens Android's setting where the user allows the app to install apps.</summary>
    void OpenInstallSetting();

    /// <summary>Opens Android's installer for the APK at <paramref name="apkPath"/>. Throws when no app can open it.</summary>
    void Install(string apkPath);
}
