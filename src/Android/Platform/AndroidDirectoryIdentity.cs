using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Android.Platform;

/// <summary>
/// The physical folder a path names, with Android's links resolved, such as <c>/data/data/&lt;app&gt;</c>, which points to
/// <c>/data/user/0/&lt;app&gt;</c>. A part of the path that doesn't exist yet stays as written, below the nearest part that does.
/// Opens nothing for write and creates nothing. Plain .NET file code, so it builds for the PC too.
/// </summary>
internal sealed class AndroidDirectoryIdentity : IDirectoryIdentity
{
    private const char Separator = '/';
    private const int MaxLinks = 40;

    /// <inheritdoc />
    /// <exception cref="IOException">A path can't be resolved, a file is where a folder is needed, or a link's target is missing.</exception>
    public bool IsSameOrDescendant(string directory, string ancestor)
    {
        RequireFullyQualified(directory, nameof(directory));
        RequireFullyQualified(ancestor, nameof(ancestor));
        var below = Resolve(directory);
        var above = Resolve(ancestor);
        return below == above || below.StartsWith(above == "/" ? above : above + Separator, StringComparison.Ordinal);
    }

    private static void RequireFullyQualified(string path, string name)
    {
        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException($"Not a full path: {path}", name);
        }
    }

    // The path without a trailing separator, except the root, which stays "/".
    private static string Resolve(string path)
    {
        var pending = new Stack<string>(Enumerable.Reverse(Path.GetFullPath(path).Split(Separator, StringSplitOptions.RemoveEmptyEntries)));
        var current = "/";
        var links = 0;
        while (pending.TryPop(out var name))
        {
            var next = Path.Join(current, name);
            if (new FileInfo(next).LinkTarget is { } target)
            {
                if (++links > MaxLinks)
                {
                    throw new IOException($"Too many links while resolving {path}.");
                }

                var resolvedTarget = Path.GetFullPath(target, current);
                if (!Directory.Exists(resolvedTarget) && !File.Exists(resolvedTarget))
                {
                    throw new IOException($"The link {next} points to {resolvedTarget}, which doesn't exist.");
                }

                // Resolve the target itself, then carry on below it.
                foreach (var part in Enumerable.Reverse(resolvedTarget.Split(Separator, StringSplitOptions.RemoveEmptyEntries)))
                {
                    pending.Push(part);
                }

                current = "/";
            }
            else if (Directory.Exists(next))
            {
                current = next;
            }
            else if (File.Exists(next))
            {
                throw new IOException($"A file, not a folder: {next}");
            }
            else
            {
                // Nothing is there, so nothing below it can be a link: the rest stays as written.
                return pending.Aggregate(next, (parent, part) => Path.Join(parent, part));
            }
        }

        return current;
    }
}
