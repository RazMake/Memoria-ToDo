using System.Xml.Linq;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.App.Tests;

/// <summary>
/// The composition root's manifest, read from the repository. Android grants the internet permission to debug builds by
/// itself but not to release builds, and the install permission lets the update banner open Android's installer.
/// </summary>
[Integration]
public sealed class AndroidManifest_permissions
{
    private static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

    private static IReadOnlyList<string> Permissions()
    {
        var path = Path.Combine(RepositoryRoot.Path, "src", "Android", "App", "AndroidManifest.xml");
        return [.. XDocument.Load(path).Root!.Elements("uses-permission")
            .Select(permission => (string?)permission.Attribute(AndroidNamespace + "name")).OfType<string>()];
    }

    [Fact]
    public void asks_for_the_internet_permission_so_a_released_app_can_sync_and_check_for_updates()
    {
        Assert.Contains("android.permission.INTERNET", Permissions());
    }

    [Fact]
    public void asks_for_the_install_permission_so_the_update_banner_can_open_androids_installer()
    {
        Assert.Contains("android.permission.REQUEST_INSTALL_PACKAGES", Permissions());
    }
}
