using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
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

[Integration]
public sealed class Android_launcher_picture
{
    [Fact]
    public async Task the_whole_checkmark_has_a_visible_margin_inside_the_round_icon_without_changing_the_desktop_artwork()
    {
        using var build = new IconBuild();
        var source = File.ReadAllBytes(build.Source);
        var result = await build.RunAsync();
        Assert.True(result.ExitCode == 0, result.Output);
        Assert.Equal(source, File.ReadAllBytes(build.Source));

        var picture = File.ReadAllBytes(Path.Combine(build.Resources, "drawable", "ic_launcher_picture.png"));
        var entry = Enumerable.Range(0, BitConverter.ToUInt16(source, 4))
            .Select(index => 6 + index * 16).Single(index => source[index] == 0 && source[index + 1] == 0);
        Assert.Equal(source.AsSpan(BitConverter.ToInt32(source, entry + 12), BitConverter.ToInt32(source, entry + 8)).ToArray(), picture);

        var foreground = XDocument.Load(build.AdaptiveIcon).Root!.Element("foreground")!;
        var inset = foreground.Element("inset")?.Attribute(AndroidManifestFile.AndroidNamespace + "inset")?.Value;
        var fraction = inset is null ? 0 : double.Parse(inset.TrimEnd('%'), CultureInfo.InvariantCulture) / 100;
        var pixels = Pixels(picture);
        var background = pixels.AsSpan(0, 4).ToArray();
        var farthest = 0d;
        var artworkPixels = 0;
        for (var y = 0; y < 256; y++)
        {
            for (var x = 0; x < 256; x++)
            {
                if (pixels.AsSpan((y * 256 + x) * 4, 4).SequenceEqual(background))
                {
                    continue;
                }

                artworkPixels++;
                var dx = Math.Max(Math.Abs(x - 128), Math.Abs(x + 1 - 128));
                var dy = Math.Max(Math.Abs(y - 128), Math.Abs(y + 1 - 128));
                farthest = Math.Max(farthest, Math.Sqrt(dx * dx + dy * dy));
            }
        }

        Assert.True(artworkPixels > 0, "The foreground still contains the checkmark.");
        // Android's 108-dp layers show through a 72-dp circle, displayed at 48 dp.
        // Reserve two displayed pixels for filtering, beyond the source pixels' outer corners.
        var radius = farthest * (1 - 2 * fraction) * 108 / 256 * 48 / 72;
        var clearance = 24 - radius - 2;
        Assert.True(clearance >= 1, $"The checkmark needs 1 dp clearance, including filtering; it has {clearance:F3} dp.");
    }

    [Fact]
    public async Task the_background_uses_the_source_colour_without_a_second_checkmark()
    {
        using var build = new IconBuild();
        build.UsePng(SolidPng([127, 53, 200]));
        var result = await build.RunAsync();
        Assert.True(result.ExitCode == 0, result.Output);
        var background = XDocument.Load(build.AdaptiveIcon).Root!.Element("background")!
            .Attribute(AndroidManifestFile.AndroidNamespace + "drawable")!.Value;
        Assert.StartsWith("@color/", background);
        var colour = Directory.EnumerateFiles(build.Resources, "*.xml", SearchOption.AllDirectories)
            .SelectMany(file => XDocument.Load(file).Root!.Elements("color"))
            .Single(element => (string?)element.Attribute("name") == background["@color/".Length..]);
        Assert.Equal("#7F35C8", colour.Value.ToUpperInvariant());
    }

    [Fact]
    public async Task a_missing_adaptive_icon_is_generated_again_even_when_the_picture_still_exists()
    {
        using var build = new IconBuild();
        var first = await build.RunAsync();
        Assert.True(first.ExitCode == 0, first.Output);
        File.Delete(build.AdaptiveIcon);

        var second = await build.RunAsync();

        Assert.True(second.ExitCode == 0, second.Output);
        Assert.True(File.Exists(build.AdaptiveIcon), "The build must replace a missing adaptive icon.");
    }

    [Fact]
    public async Task a_transparent_source_corner_fails_before_any_icon_resource_is_written()
    {
        using var build = new IconBuild();
        build.UsePng(SolidPng([127, 53, 200, 0]));

        var result = await build.RunAsync();

        Assert.NotEqual(0, result.ExitCode);
        Assert.Contains(build.Source, result.Output);
        Assert.False(Directory.Exists(build.Resources), "An invalid background must not leave generated icon resources.");
    }

    private static byte[] SolidPng(byte[] pixel)
    {
        using var png = new MemoryStream();
        png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, 256);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), 256);
        header[8] = 8;
        header[9] = pixel.Length == 3 ? (byte)2 : (byte)6;
        Chunk("IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var encoder = new ZLibStream(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            var row = new byte[1 + 256 * pixel.Length];
            for (var x = 0; x < 256; x++)
            {
                pixel.CopyTo(row, 1 + x * pixel.Length);
            }

            for (var y = 0; y < 256; y++)
            {
                encoder.Write(row);
            }
        }

        Chunk("IDAT"u8, compressed.ToArray());
        Chunk("IEND"u8, []);
        return png.ToArray();

        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
        {
            Span<byte> number = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            png.Write(number);
            png.Write(type);
            png.Write(data);
            BinaryPrimitives.WriteUInt32BigEndian(number, Crc(Crc(uint.MaxValue, type), data) ^ uint.MaxValue);
            png.Write(number);
        }
    }

    private static uint Crc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (var value in bytes)
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc >> 1) ^ ((crc & 1) != 0 ? 0xedb88320u : 0);
            }
        }

        return crc;
    }

    private static byte[] Pixels(byte[] png)
    {
        Assert.Equal(8, png[24]);
        Assert.Equal(6, png[25]);
        using var compressed = new MemoryStream();
        for (var offset = 8; offset < png.Length;)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset, 4));
            if (png.AsSpan(offset + 4, 4).SequenceEqual("IDAT"u8))
            {
                compressed.Write(png, offset + 8, length);
            }

            offset += length + 12;
        }

        compressed.Position = 0;
        using var decoded = new ZLibStream(compressed, CompressionMode.Decompress);
        var pixels = new byte[256 * 256 * 4];
        var row = new byte[256 * 4];
        for (var y = 0; y < 256; y++)
        {
            var filter = decoded.ReadByte();
            decoded.ReadExactly(row);
            for (var x = 0; x < row.Length; x++)
            {
                var index = y * row.Length + x;
                var left = x >= 4 ? pixels[index - 4] : 0;
                var above = y > 0 ? pixels[index - row.Length] : 0;
                var upperLeft = y > 0 && x >= 4 ? pixels[index - row.Length - 4] : 0;
                var predictor = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => above,
                    3 => (left + above) / 2,
                    4 => Paeth(left, above, upperLeft),
                    _ => throw new InvalidDataException($"Unsupported PNG filter {filter}."),
                };
                pixels[index] = unchecked((byte)(row[x] + predictor));
            }
        }

        return pixels;
    }

    private static int Paeth(int left, int above, int upperLeft)
    {
        var prediction = left + above - upperLeft;
        var a = Math.Abs(prediction - left);
        var b = Math.Abs(prediction - above);
        var c = Math.Abs(prediction - upperLeft);
        return a <= b && a <= c ? left : b <= c ? above : upperLeft;
    }

    private sealed class IconBuild : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "memoria-icon-" + Guid.NewGuid().ToString("N"));
        private readonly string _project;
        public string Source { get; }
        public string Resources => Path.Combine(_root, "obj", "icon", "res");
        public string AdaptiveIcon => Path.Combine(Resources, "mipmap-anydpi-v26", "ic_launcher.xml");

        public IconBuild()
        {
            Directory.CreateDirectory(_root);
            Source = Path.Combine(_root, "source.ico");
            File.Copy(Path.Combine(RepositoryRoot.Path, "src", "Desktop", "App", "app.ico"), Source);
            _project = Path.Combine(_root, "icon.proj");
            new XDocument(new XElement("Project",
                new XElement("PropertyGroup",
                    new XElement("LauncherIconSource", Source),
                    new XElement("BaseIntermediateOutputPath", "obj" + Path.DirectorySeparatorChar)),
                new XElement("Import", new XAttribute("Project",
                    Path.Combine(RepositoryRoot.Path, "src", "Android", "App", "LauncherIcon.targets"))))).Save(_project);
        }

        public void UsePng(byte[] png)
        {
            using var writer = new BinaryWriter(File.Create(Source));
            writer.Write(new byte[] { 0, 0, 1, 0, 1, 0, 0, 0, 0, 0 });
            writer.Write((ushort)1);
            writer.Write((ushort)32);
            writer.Write(png.Length);
            writer.Write(22);
            writer.Write(png);
        }

        public async Task<(int ExitCode, string Output)> RunAsync()
        {
            var dotnet = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..",
                OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet"));
            var start = new ProcessStartInfo(dotnet)
            {
                WorkingDirectory = RepositoryRoot.Path,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            foreach (var argument in new[] { "msbuild", _project, "-t:GenerateLauncherIcon", "-nologo", "-v:minimal" })
            {
                start.ArgumentList.Add(argument);
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("The icon build did not start.");
            using var bound = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var output = process.StandardOutput.ReadToEndAsync(bound.Token);
            var error = process.StandardError.ReadToEndAsync(bound.Token);
            try
            {
                await process.WaitForExitAsync(bound.Token);
                return (process.ExitCode, await output + await error);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                }
            }
        }

        public void Dispose() => Directory.Delete(_root, recursive: true);
    }

}
