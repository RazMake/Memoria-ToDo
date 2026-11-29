using System.Buffers;
using System.IO;

namespace Memoria.ToDo.Desktop.App;

/// <summary>Turns a path inside the clone, written with "/", into the full path on this device.</summary>
internal static class ClonePath
{
    private static readonly SearchValues<char> InvalidNameChars = SearchValues.Create(Path.GetInvalidFileNameChars());

    /// <summary>
    /// The full path of <paramref name="relativePath"/> in the clone at <paramref name="cloneFolder"/>.
    /// Throws <see cref="ArgumentException"/> for a path with an empty, "." or ".." part, or a part that can't be a file name,
    /// so no path can leave the clone.
    /// </summary>
    public static string Of(string cloneFolder, string relativePath)
    {
        ArgumentException.ThrowIfNullOrEmpty(relativePath);
        var parts = relativePath.Split('/');
        foreach (var part in parts)
            if (part.Length == 0 || part is "." or ".." || part.AsSpan().ContainsAny(InvalidNameChars))
                throw new ArgumentException($"'{relativePath}' isn't a path inside the clone.", nameof(relativePath));

        return Path.Combine([cloneFolder, .. parts]);
    }
}
