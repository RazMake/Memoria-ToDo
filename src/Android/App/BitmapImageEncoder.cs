using Android.Graphics;
using Android.Media;
using Memoria.ToDo.Shared.Tasks;
using Serilog;
using ImageFormat = Memoria.ToDo.Shared.Tasks.ImageFormat;

namespace Memoria.ToDo.Android.App;

/// <summary>Tasks' image tools on Android bitmaps: reads an image's format and size, and saves it scaled as PNG or JPEG.</summary>
internal sealed class BitmapImageEncoder(ILogger logger) : IImageEncoder
{
    public ImageInfo Read(byte[] image)
    {
        ArgumentNullException.ThrowIfNull(image);
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(image, 0, image.Length, bounds);
        if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
        {
            throw new InvalidDataException("The data is not an image Android can decode.");
        }

        var format = bounds.OutMimeType switch
        {
            "image/png" => ImageFormat.Png,
            "image/jpeg" => ImageFormat.Jpeg,
            _ => ImageFormat.Other,
        };
        var sideways = OrientationOf(image) >= 5;
        return sideways
            ? new ImageInfo(format, bounds.OutHeight, bounds.OutWidth)
            : new ImageInfo(format, bounds.OutWidth, bounds.OutHeight);
    }

    public byte[] SavePng(byte[] image, int longestSide) => Save(image, longestSide, Bitmap.CompressFormat.Png!, 100, flatten: false);

    public byte[] SaveJpeg(byte[] image, int longestSide, int quality) => Save(image, longestSide, Bitmap.CompressFormat.Jpeg!, quality, flatten: true);

    private byte[] Save(byte[] image, int longestSide, Bitmap.CompressFormat format, int quality, bool flatten)
    {
        // Decode no bigger than needed: the largest power of 2 that keeps the longest side at or above the one asked for.
        var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
        BitmapFactory.DecodeByteArray(image, 0, image.Length, bounds);
        var options = new BitmapFactory.Options { InSampleSize = SampleSize(Math.Max(bounds.OutWidth, bounds.OutHeight), longestSide) };
        using var decoded = Upright(
            BitmapFactory.DecodeByteArray(image, 0, image.Length, options)
                ?? throw new InvalidDataException("The data is not an image Android can decode."),
            OrientationOf(image));
        var scale = Math.Min(1.0, (double)longestSide / Math.Max(decoded.Width, decoded.Height));
        var width = Math.Max(1, (int)Math.Round(decoded.Width * scale));
        var height = Math.Max(1, (int)Math.Round(decoded.Height * scale));
        using var scaled = Bitmap.CreateScaledBitmap(decoded, width, height, true)!;
        using var output = new MemoryStream();

        // JPEG has no transparency: show transparent parts on white, not black.
        using var flat = flatten ? OnWhite(scaled) : null;
        if (!(flat ?? scaled).Compress(format, quality, output))
        {
            throw new IOException("Android couldn't save the image.");
        }

        return output.ToArray();
    }

    // The EXIF orientation (1-8) the image carries; 1, as stored, when it has none or its metadata can't be read.
    private int OrientationOf(byte[] image)
    {
        try
        {
            using var stream = new MemoryStream(image, writable: false);
            return new ExifInterface(stream).GetAttributeInt(ExifInterface.TagOrientation!, 1);
        }
        catch (Java.IO.IOException error)
        {
            logger.Warning(error, "The image's orientation couldn't be read, so the image is used as stored");
            return 1;
        }
    }

    // The bitmap turned and flipped to show as the image should; the decoded one is released once the new one exists.
    private Bitmap Upright(Bitmap decoded, int orientation)
    {
        logger.Debug("Applying the image's orientation {Orientation}", orientation);
        var matrix = new Matrix();
        switch (orientation)
        {
            case 2:
                matrix.SetScale(-1, 1);
                break;
            case 3:
                matrix.SetRotate(180);
                break;
            case 4:
                matrix.SetRotate(180);
                matrix.PostScale(-1, 1);
                break;
            case 5:
                matrix.SetRotate(90);
                matrix.PostScale(-1, 1);
                break;
            case 6:
                matrix.SetRotate(90);
                break;
            case 7:
                matrix.SetRotate(-90);
                matrix.PostScale(-1, 1);
                break;
            case 8:
                matrix.SetRotate(-90);
                break;
            default:
                return decoded;
        }

        var upright = Bitmap.CreateBitmap(decoded, 0, 0, decoded.Width, decoded.Height, matrix, true)!;
        if (upright != decoded)
        {
            decoded.Recycle();
            decoded.Dispose();
        }

        return upright;
    }

    private static int SampleSize(int decodedLongest, int longestSide)
    {
        var sample = 1;
        while (decodedLongest / (sample * 2) >= longestSide)
        {
            sample *= 2;
        }

        return sample;
    }

    private static Bitmap OnWhite(Bitmap bitmap)
    {
        var flat = Bitmap.CreateBitmap(bitmap.Width, bitmap.Height, Bitmap.Config.Argb8888!)!;
        using var canvas = new Canvas(flat);
        canvas.DrawColor(Color.White);
        canvas.DrawBitmap(bitmap, 0, 0, null);
        return flat;
    }
}
