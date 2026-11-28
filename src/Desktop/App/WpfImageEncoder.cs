using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Image tools built on WPF's imaging.</summary>
internal sealed class WpfImageEncoder(ILogger logger) : IImageEncoder
{
    public ImageInfo Read(byte[] image)
    {
        var decoder = Decode(image);
        var frame = decoder.Frames[0];
        var format = decoder switch
        {
            PngBitmapDecoder => ImageFormat.Png,
            JpegBitmapDecoder => ImageFormat.Jpeg,
            _ => ImageFormat.Other,
        };
        var (width, height) = OrientationOf(frame) is >= 5 and <= 8
            ? (frame.PixelHeight, frame.PixelWidth)
            : (frame.PixelWidth, frame.PixelHeight);
        return new ImageInfo(format, width, height);
    }

    public byte[] SavePng(byte[] image, int longestSide)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(longestSide, 1);
        return ImageBytes.Encode(new PngBitmapEncoder(), Scaled(image, longestSide));
    }

    public byte[] SaveJpeg(byte[] image, int longestSide, int quality)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(longestSide, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(quality, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(quality, 100);
        return ImageBytes.Encode(new JpegBitmapEncoder { QualityLevel = quality }, Scaled(image, longestSide));
    }

    // The picture as it shows, never scaled up, with the proportions kept. The saved image has no orientation to apply again.
    private BitmapSource Scaled(byte[] image, int longestSide)
    {
        var frame = Decode(image).Frames[0];
        var orientation = OrientationOf(frame);
        logger.Debug("Applied the image's orientation {Orientation} before saving it", orientation);
        var shown = Oriented(frame, orientation);
        var longest = Math.Max(shown.PixelWidth, shown.PixelHeight);
        if (longest <= longestSide)
        {
            return shown;
        }

        var scale = (double)longestSide / longest;
        return new TransformedBitmap(shown, new ScaleTransform(scale, scale));
    }

    // EXIF orientation 1–8: 2 mirrors left to right, 3 turns 180°, 4 mirrors top to bottom, 5 and 7 mirror left to right then
    // turn 270° and 90°, 6 and 8 turn 90° and 270°. 1, and an image with no orientation, is as stored.
    private static BitmapSource Oriented(BitmapSource source, int orientation)
    {
        if (orientation is 2 or 4 or 5 or 7)
        {
            source = new TransformedBitmap(source, new ScaleTransform(orientation == 4 ? 1 : -1, orientation == 4 ? -1 : 1));
        }

        var degrees = orientation switch { 3 => 180, 5 or 8 => 270, 6 or 7 => 90, _ => 0 };
        return degrees == 0 ? source : new TransformedBitmap(source, new RotateTransform(degrees));
    }

    private static int OrientationOf(BitmapFrame frame)
    {
        if (frame.Metadata is not BitmapMetadata metadata)
        {
            return 1;
        }

        try
        {
            return metadata.GetQuery("System.Photo.Orientation") is ushort orientation and >= 1 and <= 8 ? orientation : 1;
        }
        catch (NotSupportedException)
        {
            return 1; // The codec has no orientation, as GIF's: the image is as stored.
        }
    }

    private static BitmapDecoder Decode(byte[] image)
    {
        try
        {
            return BitmapDecoder.Create(new MemoryStream(image), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }
        catch (Exception error) when (error is NotSupportedException or FileFormatException or ArgumentException)
        {
            throw new InvalidDataException("The bytes aren't an image.", error);
        }
    }
}
