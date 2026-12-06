namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>A commit graph of named commits, for tests of the import's base choice. A commit is known once it is added.</summary>
internal sealed class FakeAncestry : IAncestry
{
    private readonly Dictionary<string, string[]> parents = new(StringComparer.Ordinal);

    /// <summary>Adds a commit with its parents, which must be added already or be unknown to the clone.</summary>
    public FakeAncestry Add(string commit, params string[] commitParents)
    {
        parents[commit] = commitParents;
        return this;
    }

    public bool Has(string sha) => parents.ContainsKey(sha);

    public bool IsAncestor(string ancestor, string descendant)
    {
        var pending = new Stack<string>(parents.GetValueOrDefault(descendant) ?? []);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        while (pending.Count > 0)
        {
            var next = pending.Pop();
            if (next == ancestor)
                return true;
            if (seen.Add(next))
            {
                foreach (var parent in parents.GetValueOrDefault(next) ?? [])
                    pending.Push(parent);
            }
        }

        return false;
    }
}
