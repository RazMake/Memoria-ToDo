namespace Memoria.ToDo.Shared.Sync;

/// <summary>Whose commit supplies the import's common version.</summary>
internal enum BaseSource
{
    /// <summary>No files: the base is empty.</summary>
    None,

    /// <summary>A commit of this branch.</summary>
    ThisBranch,

    /// <summary>A commit of the sibling branch.</summary>
    Sibling,
}

/// <summary>The import's base: whose commit, which one, and why, for the log.</summary>
internal sealed record BaseChoice(BaseSource Source, string? Commit, string Reason, bool IsWarning);

/// <summary>Picks the commit whose files are the import's common version (docs/architecture/multi-app-sync.md).</summary>
internal static class ImportBase
{
    /// <param name="a">The commit of this branch that the sibling's newest trailer names, or null.</param>
    /// <param name="carriers">Every commit of this branch whose trailer names <paramref name="b"/>; empty when there is none.</param>
    /// <param name="b">The sibling's commit that this branch's newest trailer names, or null.</param>
    public static BaseChoice Choose(string? a, IReadOnlyCollection<string> carriers, string? b, IAncestry ancestry)
    {
        if (a is not null)
        {
            if (!ancestry.Has(a))
            {
                return Missing(a);
            }

            if (carriers.Count == 0)
            {
                return new BaseChoice(BaseSource.ThisBranch, a, "this branch has no trailer, so the commit the sibling's trailer names is the base", false);
            }

            if (carriers.Any(c => a == c || ancestry.IsAncestor(c, a)))
            {
                return new BaseChoice(BaseSource.ThisBranch, a, "the commit the sibling's trailer names is one carrying this branch's trailer, or comes after it", false);
            }
        }

        if (b is null)
        {
            return new BaseChoice(BaseSource.None, null, "neither branch has a trailer", false);
        }

        return ancestry.Has(b)
            ? new BaseChoice(BaseSource.Sibling, b, "the commit this branch's trailer names is the base", false)
            : Missing(b);
    }

    private static BaseChoice Missing(string commit) =>
        new(BaseSource.None, null, $"the base commit {commit} is missing from the clone", true);
}
