using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// Which commit's files are the import's common version (docs/architecture/multi-app-sync.md, "The merge base is the commit a
/// trailer names, found through every parent"). <c>a</c> is the memoria-todo commit the sibling's trailer names, <c>carriers</c>
/// the commits on this branch carrying a trailer that names <c>b</c> (several when two desktops imported the same commit), and
/// <c>b</c> the sibling commit those trailers name; <c>a</c> and <c>b</c> are null, and <c>carriers</c> empty, when there is none.
/// </summary>
[Unit]
public sealed class ImportBaseTests
{
    [Fact]
    public void Uses_no_files_and_logs_no_warning_when_neither_side_has_a_trailer()
    {
        var choice = ImportBase.Choose(a: null, carriers: [], b: null, new FakeAncestry());

        Assert.Equal(BaseSource.None, choice.Source);
        Assert.Null(choice.Commit);
        Assert.False(choice.IsWarning);
    }

    [Fact]
    public void Uses_the_sibling_commit_this_branchs_trailer_names_when_the_sibling_has_no_trailer()
    {
        var choice = ImportBase.Choose(a: null, carriers: ["c1"], b: "b1", new FakeAncestry().Add("c1").Add("b1"));

        Assert.Equal(BaseSource.Sibling, choice.Source);
        Assert.Equal("b1", choice.Commit);
        Assert.False(choice.IsWarning);
    }

    [Fact]
    public void Uses_the_commit_the_siblings_trailer_names_when_this_branch_has_no_trailer()
    {
        var choice = ImportBase.Choose(a: "a1", carriers: [], b: null, new FakeAncestry().Add("a1"));

        Assert.Equal(BaseSource.ThisBranch, choice.Source);
        Assert.Equal("a1", choice.Commit);
        Assert.False(choice.IsWarning);
    }

    [Fact]
    public void Uses_the_named_commit_when_it_is_the_commit_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("a1", "b1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["a1"], b: "b1", ancestry);

        Assert.Equal(BaseSource.ThisBranch, choice.Source);
        Assert.Equal("a1", choice.Commit);
    }

    [Fact]
    public void Uses_the_named_commit_when_it_comes_after_the_commit_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("c1").Add("a1", "c1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1"], b: "b1", ancestry);

        Assert.Equal(BaseSource.ThisBranch, choice.Source);
        Assert.Equal("a1", choice.Commit);
    }

    [Fact]
    public void Uses_the_sibling_commit_when_the_named_commit_comes_before_the_commit_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("a1").Add("c1", "a1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1"], b: "b1", ancestry);

        Assert.Equal(BaseSource.Sibling, choice.Source);
        Assert.Equal("b1", choice.Commit);
        Assert.False(choice.IsWarning);
    }

    [Fact]
    public void Uses_the_named_commit_when_it_is_the_second_of_two_commits_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("c1").Add("c2").Add("a1", "c2");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1", "c2"], b: "b1", ancestry);

        Assert.Equal(BaseSource.ThisBranch, choice.Source);
        Assert.Equal("a1", choice.Commit);
    }

    [Fact]
    public void Uses_the_named_commit_when_it_comes_after_only_the_second_of_two_commits_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("c1").Add("c2").Add("x1", "c2").Add("a1", "x1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1", "c2"], b: "b1", ancestry);

        Assert.Equal(BaseSource.ThisBranch, choice.Source);
        Assert.Equal("a1", choice.Commit);
    }

    [Fact]
    public void Uses_the_sibling_commit_when_the_named_commit_comes_after_neither_of_two_commits_carrying_this_branchs_trailer()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("a1").Add("c1", "a1").Add("c2", "a1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1", "c2"], b: "b1", ancestry);

        Assert.Equal(BaseSource.Sibling, choice.Source);
        Assert.Equal("b1", choice.Commit);
        Assert.False(choice.IsWarning);
    }

    [Fact]
    public void Uses_the_sibling_commit_when_the_named_commit_and_the_carrying_commit_are_unrelated()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("a1").Add("c1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1"], b: "b1", ancestry);

        Assert.Equal(BaseSource.Sibling, choice.Source);
        Assert.Equal("b1", choice.Commit);
    }

    [Fact]
    public void Uses_no_files_and_warns_when_the_commit_to_use_is_missing_from_the_clone()
    {
        var onlyA = ImportBase.Choose(a: "a1", carriers: [], b: null, new FakeAncestry());
        var onlyB = ImportBase.Choose(a: null, carriers: ["c1"], b: "b1", new FakeAncestry().Add("c1"));

        Assert.Equal(BaseSource.None, onlyA.Source);
        Assert.True(onlyA.IsWarning);
        Assert.Equal(BaseSource.None, onlyB.Source);
        Assert.True(onlyB.IsWarning);
    }

    [Fact]
    public void Does_not_fall_back_to_the_other_commit_when_the_one_to_use_is_missing()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("c1");

        var choice = ImportBase.Choose(a: "a1", carriers: ["c1"], b: "b1", ancestry);

        Assert.Equal(BaseSource.None, choice.Source);
        Assert.Null(choice.Commit);
        Assert.True(choice.IsWarning);
    }
}
