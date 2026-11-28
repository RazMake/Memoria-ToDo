using Android.Content;
using AndroidUri = Android.Net.Uri;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Reads the bytes of a picture the Photo Picker gave Add.</summary>
internal static class PictureReader
{
    /// <exception cref="IOException">The picture can't be opened or read, or Android denies access to it.</exception>
    public static byte[] Read(ContentResolver resolver, AndroidUri uri)
    {
        try
        {
            using var stream = resolver.OpenInputStream(uri) ?? throw new IOException($"Android has no picture at {uri}.");
            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            return copy.ToArray();
        }
        catch (Exception failure) when (failure is Java.IO.IOException or Java.Lang.SecurityException)
        {
            throw new IOException(failure.Message, failure);
        }
    }
}
