using Android.App;
using Android.Content;
using AndroidX.Core.Content;

namespace Memoria.ToDo.Android.Shell;

/// <summary>
/// The provider that shares the downloaded APK with Android's installer. It exposes only the download folder in the cache, as
/// Resources/xml/shell_update_paths.xml says. Its name and authority stay the same across updates.
/// </summary>
[ContentProvider([ApplicationIdPlaceholder + AuthoritySuffix], Name = "memoria.todo.shell.UpdateFiles", Exported = false, GrantUriPermissions = true)]
[MetaData("android.support.FILE_PROVIDER_PATHS", Resource = "@xml/shell_update_paths")]
internal sealed class UpdateFiles : FileProvider
{
    /// <summary>What follows the app's ID in the provider's authority.</summary>
    public const string AuthoritySuffix = ".updates";

    private const string ApplicationIdPlaceholder = "${applicationId}";
}
