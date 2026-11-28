using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The WPF image tools, on images made in memory by WPF's own encoders and read back by WPF's own decoders,
/// so each test checks the adapter against an independent reading.
/// </summary>
[Integration]
public sealed class WpfImageEncoderTests
{
    private readonly InMemoryLogSink log = new();
    private readonly IImageEncoder encoder;

    public WpfImageEncoderTests() => encoder = new WpfImageEncoder(log.CreateLogger());

    // Logging: an image with no orientation, or one that is read fine, is nothing to warn about.

    [Fact]
    public void Logs_no_Warning_for_images_that_carry_no_orientation()
    {
        var png = Image(new PngBitmapEncoder(), 40, 30);
        var jpeg = Image(new JpegBitmapEncoder(), 40, 30);

        encoder.Read(png);
        encoder.Read(jpeg);
        encoder.SavePng(png, 20);
        encoder.SavePng(jpeg, 20);
        encoder.SaveJpeg(png, 20, 80);
        encoder.SaveJpeg(jpeg, 20, 80);

        log.Events.AssertNoProblems();
    }

    [Theory]
    [InlineData(ImageFormat.Other, "gif")]
    [InlineData(ImageFormat.Other, "bmp")]
    public void Reads_and_saves_a_GIF_or_BMP_as_stored_and_logs_no_Warning_though_its_codec_has_no_orientation(ImageFormat format, string kind)
    {
        BitmapEncoder wpfEncoder = kind == "gif" ? new GifBitmapEncoder() : new BmpBitmapEncoder();
        var image = Image(wpfEncoder, 40, 30);

        Assert.Equal(new ImageInfo(format, 40, 30), encoder.Read(image));
        Assert.Equal((40, 30), SizeOf(encoder.SavePng(image, 100)));
        Assert.Equal((20, 15), SizeOf(encoder.SavePng(image, 20)));
        Assert.Equal((20, 15), SizeOf(encoder.SaveJpeg(image, 20, 80)));
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Logs_no_Warning_for_a_JPEG_whose_orientation_is_read()
    {
        var jpeg = OrientedJpeg(6);

        encoder.Read(jpeg);
        encoder.SaveJpeg(jpeg, 40, 80);

        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Reads_a_PNG_with_its_size()
    {
        Assert.Equal(new ImageInfo(ImageFormat.Png, 40, 30), encoder.Read(Image(new PngBitmapEncoder(), 40, 30)));
    }

    [Fact]
    public void Reads_a_JPEG_with_its_size()
    {
        Assert.Equal(new ImageInfo(ImageFormat.Jpeg, 40, 30), encoder.Read(Image(new JpegBitmapEncoder(), 40, 30)));
    }

    [Fact]
    public void Reads_any_other_image_format_as_Other_with_its_size()
    {
        Assert.Equal(new ImageInfo(ImageFormat.Other, 40, 30), encoder.Read(Image(new BmpBitmapEncoder(), 40, 30)));
    }

    [Fact]
    public void Refuses_to_read_bytes_that_are_not_an_image()
    {
        Assert.Throws<InvalidDataException>(() => encoder.Read([1, 2, 3, 4]));
        Assert.Throws<InvalidDataException>(() => encoder.Read([]));
    }

    [Fact]
    public void Saves_a_wide_PNG_scaled_down_keeping_its_proportions()
    {
        var saved = encoder.SavePng(Image(new PngBitmapEncoder(), 400, 200), 100);

        Assert.Equal((100, 50), SizeOf(saved));
    }

    [Fact]
    public void Saves_a_tall_PNG_scaled_down_keeping_its_proportions()
    {
        var saved = encoder.SavePng(Image(new PngBitmapEncoder(), 200, 400), 100);

        Assert.Equal((50, 100), SizeOf(saved));
    }

    [Fact]
    public void Saves_a_PNG_as_PNG_whatever_the_source_format()
    {
        var saved = encoder.SavePng(Image(new JpegBitmapEncoder(), 40, 30), 100);

        Assert.IsType<PngBitmapDecoder>(BitmapDecoder.Create(new MemoryStream(saved), BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
    }

    [Fact]
    public void Never_scales_an_image_up()
    {
        Assert.Equal((40, 30), SizeOf(encoder.SavePng(Image(new PngBitmapEncoder(), 40, 30), 1000)));
        Assert.Equal((40, 30), SizeOf(encoder.SaveJpeg(Image(new PngBitmapEncoder(), 40, 30), 1000, 80)));
    }

    [Fact]
    public void Saves_a_JPEG_as_JPEG_whatever_the_source_format()
    {
        var saved = encoder.SaveJpeg(Image(new PngBitmapEncoder(), 40, 30), 100, 80);

        Assert.IsType<JpegBitmapDecoder>(BitmapDecoder.Create(new MemoryStream(saved), BitmapCreateOptions.None, BitmapCacheOption.OnLoad));
    }

    [Fact]
    public void A_lower_JPEG_quality_gives_fewer_bytes()
    {
        var source = Image(new PngBitmapEncoder(), 200, 200, noisy: true);

        var low = encoder.SaveJpeg(source, 200, 10);
        var high = encoder.SaveJpeg(source, 200, 95);

        Assert.True(low.Length < high.Length, $"Quality 10 gave {low.Length} bytes, quality 95 gave {high.Length}.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(101)]
    public void Refuses_a_JPEG_quality_outside_1_to_100(int quality)
    {
        var source = Image(new PngBitmapEncoder(), 40, 30);

        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SaveJpeg(source, 100, quality));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Refuses_a_longest_side_below_1(int longestSide)
    {
        var source = Image(new PngBitmapEncoder(), 40, 30);

        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SavePng(source, longestSide));
        Assert.Throws<ArgumentOutOfRangeException>(() => encoder.SaveJpeg(source, longestSide, 80));
    }

    [Fact]
    public void Refuses_to_save_bytes_that_are_not_an_image()
    {
        Assert.Throws<InvalidDataException>(() => encoder.SavePng([1, 2, 3, 4], 100));
        Assert.Throws<InvalidDataException>(() => encoder.SaveJpeg([1, 2, 3, 4], 100, 80));
    }

    // The EXIF orientation: every size and every saved image is as the picture shows, not as it is stored.

    private const int StoredWidth = 80;
    private const int StoredHeight = 40;

    [Theory]
    [InlineData(1, 80, 40)]
    [InlineData(2, 80, 40)]
    [InlineData(3, 80, 40)]
    [InlineData(4, 80, 40)]
    [InlineData(5, 40, 80)]
    [InlineData(6, 40, 80)]
    [InlineData(7, 40, 80)]
    [InlineData(8, 40, 80)]
    public void Reads_the_size_as_the_picture_shows_with_its_EXIF_orientation_applied(int orientation, int width, int height)
    {
        Assert.Equal(new ImageInfo(ImageFormat.Jpeg, width, height), encoder.Read(OrientedJpeg(orientation)));
    }

    // The stored picture is wide, with a red block at its top left. Each row says where the block shows, and the size shown, once
    // the picture is scaled to a longest side of 40.
    [Theory]
    [InlineData(true, 6, "top right", 20, 40)]
    [InlineData(false, 6, "top right", 20, 40)]
    [InlineData(true, 7, "bottom right", 20, 40)]
    [InlineData(false, 7, "bottom right", 20, 40)]
    [InlineData(true, 2, "top right", 40, 20)]
    [InlineData(false, 2, "top right", 40, 20)]
    public void Saves_a_scaled_image_as_the_picture_shows_it(bool asPng, int orientation, string block, int width, int height)
    {
        var source = OrientedJpeg(orientation);

        var saved = asPng ? encoder.SavePng(source, 40) : encoder.SaveJpeg(source, 40, 95);

        Assert.Equal((width, height), SizeOf(saved));
        Assert.Equal(block, RedBlockCorner(saved));
    }

    [Fact]
    public void Saves_a_JPEG_with_no_orientation_left_to_apply_again_when_it_is_read_back()
    {
        var saved = encoder.SaveJpeg(OrientedJpeg(6), 40, 95);

        var orientation = ((BitmapMetadata?)BitmapDecoder.Create(new MemoryStream(saved), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0].Metadata)
            ?.GetQuery("/app1/ifd/{ushort=274}");
        Assert.True(orientation is null or (ushort)1, $"The saved JPEG still says orientation {orientation}.");
    }

    /// <summary>A wide JPEG with a red block at its top left, whose EXIF orientation is <paramref name="orientation"/>.</summary>
    private static byte[] OrientedJpeg(int orientation)
    {
        var pixels = new byte[StoredWidth * StoredHeight * 4];
        for (var y = 0; y < StoredHeight; y++)
        {
            for (var x = 0; x < StoredWidth; x++)
            {
                var red = x < 20 && y < 20;
                var at = (y * StoredWidth + x) * 4;
                pixels[at] = (byte)(red ? 0 : 200);
                pixels[at + 1] = (byte)(red ? 0 : 200);
                pixels[at + 2] = (byte)(red ? 255 : 200);
            }
        }

        var bitmap = BitmapSource.Create(StoredWidth, StoredHeight, 96, 96, PixelFormats.Bgr32, null, pixels, StoredWidth * 4);
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=274}", (ushort)orientation);
        var wpfEncoder = new JpegBitmapEncoder { QualityLevel = 100 };
        wpfEncoder.Frames.Add(BitmapFrame.Create(bitmap, null, metadata, null));
        using var stream = new MemoryStream();
        wpfEncoder.Save(stream);
        return stream.ToArray();
    }

    /// <summary>Which corner of the image is red, found by looking just inside each corner; fails unless exactly one is.</summary>
    private static string RedBlockCorner(byte[] image)
    {
        var frame = BitmapDecoder.Create(new MemoryStream(image), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var converted = new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0);
        var width = converted.PixelWidth;
        var height = converted.PixelHeight;
        var pixels = new byte[width * height * 4];
        converted.CopyPixels(pixels, width * 4, 0);

        bool IsRed(int x, int y)
        {
            var at = (y * width + x) * 4;
            return pixels[at + 2] > 180 && pixels[at + 1] < 110 && pixels[at] < 110;
        }

        const int Inset = 3;
        var corners = new (string Name, int X, int Y)[]
        {
            ("top left", Inset, Inset),
            ("top right", width - 1 - Inset, Inset),
            ("bottom left", Inset, height - 1 - Inset),
            ("bottom right", width - 1 - Inset, height - 1 - Inset),
        };
        return Assert.Single(corners, corner => IsRed(corner.X, corner.Y)).Name;
    }

    // An image made with the WPF encoder, so the adapter is checked against WPF itself rather than against its own output.
    private static byte[] Image(BitmapEncoder wpfEncoder, int width, int height, bool noisy = false)
    {
        var pixels = new byte[width * height * 4];
        if (noisy)
        {
            new Random(1).NextBytes(pixels);
        }
        else
        {
            Array.Fill(pixels, (byte)200);
        }

        var bitmap = BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgr32, null, pixels, width * 4);
        wpfEncoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = new MemoryStream();
        wpfEncoder.Save(stream);
        return stream.ToArray();
    }

    private static (int Width, int Height) SizeOf(byte[] image)
    {
        var frame = BitmapDecoder.Create(new MemoryStream(image), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        return (frame.PixelWidth, frame.PixelHeight);
    }
}
