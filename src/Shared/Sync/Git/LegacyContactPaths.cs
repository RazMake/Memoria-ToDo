using Memoria.ToDo.Shared.Contacts;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>An old-layout contact file and the path where Contacts says it now belongs.</summary>
internal sealed record LegacyMove(string OldPath, string NewPath);

/// <summary>Finds the legacy contact files among paths, as Contacts' rules map them. Sync knows no contact paths itself.</summary>
internal static class LegacyContactPaths
{
    /// <summary>The paths Contacts' rules move, each with its new path, in ordinal order of the old path. Other paths are left out.</summary>
    public static IReadOnlyList<LegacyMove> In(IEnumerable<string> paths, IContactFileRules contacts)
    {
        var moves = new List<LegacyMove>();
        foreach (var path in paths)
        {
            if (contacts.CurrentPathOf(path) is { } current)
            {
                moves.Add(new LegacyMove(path, current));
            }
        }

        moves.Sort((a, b) => string.CompareOrdinal(a.OldPath, b.OldPath));
        return moves;
    }
}
