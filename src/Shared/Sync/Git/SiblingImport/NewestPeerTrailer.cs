namespace Memoria.ToDo.Shared.Sync;

/// <summary>The commit a side's newest trailer names; <see cref="IsUnordered"/> when the named commits have no newest.</summary>
internal sealed record NewestTrailer(string? Commit, bool IsUnordered);

/// <summary>Picks, of the commits a side's trailers name, the one all the others come before.</summary>
internal static class NewestPeerTrailer
{
    public static NewestTrailer Pick(IReadOnlyCollection<string> named, IAncestry ancestry)
    {
        var commits = named.Distinct(StringComparer.Ordinal).ToList();
        if (commits.Count == 0)
        {
            return new NewestTrailer(null, false);
        }

        foreach (var candidate in commits)
        {
            if (commits.All(other => other == candidate || ancestry.IsAncestor(other, candidate)))
            {
                return new NewestTrailer(candidate, false);
            }
        }

        return new NewestTrailer(null, true);
    }
}
