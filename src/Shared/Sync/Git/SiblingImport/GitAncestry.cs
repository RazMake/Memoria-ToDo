using LibGit2Sharp;

namespace Memoria.ToDo.Shared.Sync;

/// <summary>The clone's commit graph, read through LibGit2Sharp.</summary>
internal sealed class GitAncestry(Repository repo) : IAncestry
{
    public bool Has(string sha) => repo.Lookup<Commit>(sha) is not null;

    public bool IsAncestor(string ancestor, string descendant) =>
        repo.Lookup<Commit>(ancestor) is { } early
        && repo.Lookup<Commit>(descendant) is { } late
        && early.Id != late.Id
        && repo.ObjectDatabase.FindMergeBase(early, late)?.Id == early.Id;
}
