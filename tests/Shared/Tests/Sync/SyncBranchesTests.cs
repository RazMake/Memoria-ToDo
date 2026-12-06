using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// The branch names the app syncs on and the old branch it still merges in (docs/architecture/sync.md, "Sync uses the
/// memoria-todo branch and moves a clone off main once").
/// </summary>
[Unit]
public sealed class SyncBranchesTests
{
    [Theory]
    [InlineData("main")]
    [InlineData("master")]
    [InlineData("trunk")]
    public void The_old_branch_is_the_remotes_default_branch(string defaultBranch) =>
        Assert.Equal(defaultBranch, SyncBranches.OldBranchOf(defaultBranch));

    [Theory]
    [InlineData("memoria-todo")]
    [InlineData("memoria-obsidian")]
    [InlineData(null)]
    public void There_is_no_old_branch_when_the_remotes_default_is_an_app_branch_or_unknown(string? defaultBranch) =>
        Assert.Null(SyncBranches.OldBranchOf(defaultBranch));
}
