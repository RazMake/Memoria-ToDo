using System.IO;
using Memoria.ToDo.Shared.Platform;
using Serilog;

namespace Memoria.ToDo.Desktop.App;

/// <summary>One example to write: its full path and its bytes.</summary>
internal readonly record struct ExampleFile(string Path, byte[] Content);

/// <summary>
/// Writes example files so that none replaces a file: each goes to a temporary file beside its place, then moves there, and a move fails
/// when the place is taken. When a step fails or is cancelled, it removes only the files this call made, then throws.
/// </summary>
internal sealed class ExampleWriter(IFileSystem files, ILogger logger)
{
    /// <summary>
    /// Writes every example. A failure or cancellation is thrown as it is after the cleanup, or, when the cleanup also fails,
    /// as an <see cref="AggregateException"/> with the failure first and one <see cref="IOException"/> naming each path left behind.
    /// </summary>
    public void Write(IReadOnlyList<ExampleFile> examples, CancellationToken cancellationToken)
    {
        // Each entry is a file this call made; its content is null while it is still a temporary file.
        var made = new List<(string Path, byte[]? Content)>();
        try
        {
            foreach (var (path, content) in examples)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
                made.Add((temporary, null));
                files.WriteFile(temporary, content);
                files.MoveFile(temporary, path);
                made[^1] = (path, content);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (Exception failure)
        {
            var failures = new FailureList();
            failures.Add(failure);
            for (var i = made.Count - 1; i >= 0; i--)
            {
                var (path, content) = made[i];
                failures.Attempt(() => Remove(path, content));
            }

            failures.ThrowIfAny();
            throw;
        }
    }

    /// <summary>Removes a temporary file, or an example only when it still holds the bytes this call wrote; one someone replaced stays.</summary>
    private void Remove(string path, byte[]? written)
    {
        try
        {
            if (written is not null)
            {
                byte[] current;
                try
                {
                    current = files.ReadFile(path);
                }
                catch (FileNotFoundException)
                {
                    logger.Debug("The example {Path} is already gone, so the undo has nothing to remove.", path);
                    return;
                }

                if (!current.AsSpan().SequenceEqual(written))
                {
                    logger.Debug("The example {Path} was changed after it was written, so the undo keeps it.", path);
                    return;
                }
            }

            files.DeleteFile(path);
        }
        catch (Exception e)
        {
            throw new IOException($"Couldn't remove '{path}', which the failed attempt to add examples made. Remove it by hand.", e);
        }
    }
}
