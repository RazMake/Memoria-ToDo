using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Platform;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>
/// What an import changes in this branch's contact files. <see cref="Changes"/> maps each path whose merged file differs from this
/// branch's to its new content, null for a deletion. When a file can't be read, <see cref="Unreadable"/> reports it and there are no changes.
/// </summary>
internal sealed record ImportMergeResult(bool NothingNew, IReadOnlyDictionary<string, byte[]?> Changes, ISkippedRepositoryFile? Unreadable);

/// <summary>
/// Merges the sibling's contact files into this branch's, each through Contacts' merge with the base as the common version, this
/// branch as local and the sibling as remote. Files Contacts doesn't hold are never read.
/// </summary>
internal static class SiblingImportMerge
{
    private static readonly Dictionary<string, byte[]?> NoChanges = [];

    public static ImportMergeResult Run(
        IContactFileRules contacts,
        IReadOnlyDictionary<string, byte[]> basis,
        IReadOnlyDictionary<string, byte[]> local,
        IReadOnlyDictionary<string, byte[]> sibling)
    {
        if (SameHeldFiles(contacts, basis, sibling))
        {
            return new ImportMergeResult(true, NoChanges, null);
        }

        var changes = new Dictionary<string, byte[]?>(StringComparer.Ordinal);
        var paths = new HashSet<string>(StringComparer.Ordinal);
        foreach (var files in new[] { basis, local, sibling })
        {
            paths.UnionWith(files.Keys.Where(contacts.Holds));
        }

        foreach (var path in paths)
        {
            var mine = local.GetValueOrDefault(path);
            byte[]? merged;
            try
            {
                merged = contacts.Merge(path, basis.GetValueOrDefault(path), mine, sibling.GetValueOrDefault(path));
            }
            catch (InvalidDataException ex)
            {
                return new ImportMergeResult(false, NoChanges, SkippedFile.Of(path, ex));
            }

            if (merged is null ? mine is not null : !FileMergePlan.SameContent(merged, mine))
            {
                changes[path] = merged;
            }
        }

        return new ImportMergeResult(false, changes, null);
    }

    // Whether both sides hold the same contact files with the same content, ignoring every other file.
    private static bool SameHeldFiles(IContactFileRules contacts, IReadOnlyDictionary<string, byte[]> basis, IReadOnlyDictionary<string, byte[]> sibling)
    {
        var siblingCount = 0;
        foreach (var (path, content) in sibling)
        {
            if (!contacts.Holds(path))
            {
                continue;
            }

            siblingCount++;
            if (!basis.TryGetValue(path, out var other) || !FileMergePlan.SameContent(content, other))
            {
                return false;
            }
        }

        return siblingCount == basis.Keys.Count(contacts.Holds);
    }
}
