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
    private static IReadOnlyList<string> Permissions() =>
        [.. AndroidManifestFile.Root().Elements("uses-permission")
            .Select(permission => (string?)permission.Attribute(AndroidManifestFile.AndroidNamespace + "name")).OfType<string>()];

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

/// <summary>
/// The launcher icon's link: the manifest names an adaptive icon resource, and the desktop's <c>app.ico</c>, which the
/// Android build makes that icon from, holds the 256-pixel PNG image the build takes.
/// </summary>
[Integration]
public sealed class AndroidManifest_launcher_icon
{
    private const int IcoHeaderSize = 6;
    private const int IcoEntrySize = 16;

    [Fact]
    public void names_an_adaptive_icon_resource_for_the_app()
    {
        var icon = (string?)AndroidManifestFile.Root().Element("application")!
            .Attribute(AndroidManifestFile.AndroidNamespace + "icon");

        Assert.NotNull(icon);
        Assert.StartsWith("@mipmap/", icon);
    }

    [Fact]
    public void the_desktop_icon_holds_a_256_pixel_image_stored_as_png()
    {
        var bytes = File.ReadAllBytes(Path.Combine(RepositoryRoot.Path, "src", "Desktop", "App", "app.ico"));
        var count = BitConverter.ToUInt16(bytes, 4);

        var png256 = Enumerable.Range(0, count).Select(i => IcoHeaderSize + i * IcoEntrySize)
            .Where(entry => bytes[entry] == 0 && bytes[entry + 1] == 0) // 0 means 256 in an icon entry
            .Select(entry => (Size: BitConverter.ToInt32(bytes, entry + 8), Offset: BitConverter.ToInt32(bytes, entry + 12)))
            .Any(image => image.Size >= 8 && bytes.AsSpan(image.Offset, 8)
                .SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));

        Assert.True(png256, "app.ico has no 256x256 image stored as PNG.");
    }
}

internal static class AndroidManifestFile
{
    internal static readonly XNamespace AndroidNamespace = "http://schemas.android.com/apk/res/android";

    internal static XElement Root() =>
        XDocument.Load(Path.Combine(RepositoryRoot.Path, "src", "Android", "App", "AndroidManifest.xml")).Root!;
}
