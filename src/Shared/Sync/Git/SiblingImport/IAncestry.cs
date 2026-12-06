namespace Memoria.ToDo.Shared.Sync;

/// <summary>What the import asks of the clone's commit graph. Commits are named by their sha.</summary>
internal interface IAncestry
{
    /// <summary>Whether the clone has this commit.</summary>
    bool Has(string sha);

    /// <summary>Whether <paramref name="ancestor"/> is strictly before <paramref name="descendant"/>: a commit is not its own ancestor.</summary>
    bool IsAncestor(string ancestor, string descendant);
}
