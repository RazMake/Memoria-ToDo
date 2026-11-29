using System.Security.Cryptography;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Shared.Tasks;
using Serilog;

namespace Memoria.ToDo.Android.Configure;

/// <summary>
/// Carries the tasks the phone holds into a new clone: the step Configure passes to Sync's clone. It copies each task the
/// clone lacks with its images, merges a task both hold with Tasks' rules and no common basis, and does the same for
/// <c>settings.json</c> and <c>tags.json</c>. It changes only the new folder.
/// </summary>
internal sealed class ConfigureCarryIn(IRepositoryFileRules rules, IFileSystem files, ILogger logger)
{
    // A hash of each task file the first carry-in read, by file name, until Forget. Null when there's no record.
    private Dictionary<string, byte[]>? _copied;

    /// <summary>
    /// Carries the tasks, images, settings and tags of <paramref name="from"/> into <paramref name="to"/>, remembers a hash of
    /// each task file it read, and returns how many tasks it carried.
    /// </summary>
    public int Run(string from, string to, CancellationToken cancellationToken)
    {
        _copied = null;
        var copied = new Dictionary<string, byte[]>();
        var carried = Carry(from, to, copied, null, cancellationToken);
        // Set only once the copy completed, so a failed one leaves no record.
        _copied = copied;
        return carried;
    }

    /// <summary>
    /// Carries what is new or changed in <paramref name="from"/> since <see cref="Run"/> read it, and returns how many tasks it carried.
    /// Task files unchanged since then are skipped. With no record of the first carry-in, it carries everything.
    /// </summary>
    public int CatchUp(string from, string to, CancellationToken cancellationToken) =>
        Carry(from, to, null, _copied, cancellationToken);

    /// <summary>Drops the remembered hashes, once the folder they describe is gone.</summary>
    public void Forget() => _copied = null;

    private int Carry(string from, string to, Dictionary<string, byte[]>? record, Dictionary<string, byte[]>? unchangedSince, CancellationToken cancellationToken)
    {
        var carried = 0;
        var excluded = 0;
        var unchanged = 0;
        foreach (var path in files.ListFiles(Path.Combine(from, rules.TasksFolderName)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = Path.GetFileName(path);
            if (rules.TaskIdInPath($"{rules.TasksFolderName}/{name}") is not { } id)
            {
                excluded++;
                continue;
            }

            var local = files.ReadFile(path);
            var hash = SHA256.HashData(local);
            if (unchangedSince is not null && unchangedSince.TryGetValue(name, out var before) && hash.AsSpan().SequenceEqual(before))
            {
                unchanged++;
                continue;
            }

            if (record is not null)
            {
                record[name] = hash;
            }

            Carry(local, Path.Combine(to, rules.TasksFolderName, name), (mine, remote) => rules.MergeTask(id, null, mine, remote));
            CopyMissingImages(Path.Combine(from, rules.ImagesFolderName, id), Path.Combine(to, rules.ImagesFolderName, id), cancellationToken);
            carried++;
        }

        Carry(Path.Combine(from, rules.SettingsFileName), Path.Combine(to, rules.SettingsFileName), (local, remote) => rules.MergeSettings(null, local, remote));
        Carry(Path.Combine(from, rules.TagColorsFileName), Path.Combine(to, rules.TagColorsFileName), (local, remote) => rules.MergeTagColors(null, local, remote));
        if (excluded > 0)
        {
            logger.Debug("Configure left {Count} files in {Folder} out of the carry-in, since they aren't task files", excluded, Path.Combine(from, rules.TasksFolderName));
        }

        if (unchangedSince is not null)
        {
            logger.Debug("Configure's catch-up skipped {Count} task files unchanged since the copy", unchanged);
        }

        return carried;
    }

    private void Carry(string source, string target, Func<byte[], byte[], byte[]?> merge)
    {
        if (!files.FileExists(source))
        {
            return;
        }

        Carry(files.ReadFile(source), target, merge);
    }

    // Copies the bytes when the target lacks the file, leaves one with the same bytes alone, and otherwise merges the two, writing only a result that differs from the target's.
    private void Carry(byte[] local, string target, Func<byte[], byte[], byte[]?> merge)
    {
        if (!files.FileExists(target))
        {
            files.WriteFile(target, local);
            return;
        }

        var remote = files.ReadFile(target);
        if (local.AsSpan().SequenceEqual(remote))
        {
            return;
        }

        if (merge(local, remote) is { } merged && !merged.AsSpan().SequenceEqual(remote))
        {
            files.WriteFile(target, merged);
        }
    }

    private void CopyMissingImages(string from, string to, CancellationToken cancellationToken)
    {
        foreach (var image in files.ListFiles(from))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var target = Path.Combine(to, Path.GetFileName(image));
            if (!files.FileExists(target))
            {
                files.WriteFile(target, files.ReadFile(image));
            }
        }
    }
}
