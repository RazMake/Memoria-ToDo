using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// A side's newest trailer: of the commits the trailers found on its history name, the one all the others come before
/// (docs/architecture/multi-app-sync.md, "The merge base is the commit a trailer names, found through every parent").
/// </summary>
[Unit]
public sealed class NewestPeerTrailerTests
{
    [Fact]
    public void There_is_no_trailer_when_the_walk_found_none()
    {
        var pick = NewestPeerTrailer.Pick([], new FakeAncestry());

        Assert.Null(pick.Commit);
        Assert.False(pick.IsUnordered);
    }

    [Fact]
    public void A_single_named_commit_is_the_newest()
    {
        var pick = NewestPeerTrailer.Pick(["b1"], new FakeAncestry().Add("b1"));

        Assert.Equal("b1", pick.Commit);
        Assert.False(pick.IsUnordered);
    }

    [Fact]
    public void The_commit_all_the_others_come_before_is_the_newest()
    {
        var ancestry = new FakeAncestry().Add("b1").Add("b2", "b1").Add("b3", "b2");

        var pick = NewestPeerTrailer.Pick(["b2", "b1", "b3"], ancestry);

        Assert.Equal("b3", pick.Commit);
        Assert.False(pick.IsUnordered);
    }

    [Fact]
    public void A_commit_named_twice_counts_once()
    {
        var pick = NewestPeerTrailer.Pick(["b1", "b1"], new FakeAncestry().Add("b1"));

        Assert.Equal("b1", pick.Commit);
        Assert.False(pick.IsUnordered);
    }

    [Fact]
    public void Commits_in_no_order_have_no_newest_and_are_reported_unordered()
    {
        var ancestry = new FakeAncestry().Add("root").Add("b1", "root").Add("b2", "root");

        var pick = NewestPeerTrailer.Pick(["b1", "b2"], ancestry);

        Assert.Null(pick.Commit);
        Assert.True(pick.IsUnordered);
    }

    [Fact]
    public void An_unordered_pair_among_ordered_commits_is_unordered()
    {
        var ancestry = new FakeAncestry().Add("root").Add("b1", "root").Add("b2", "b1").Add("b3", "b1");

        var pick = NewestPeerTrailer.Pick(["b1", "b2", "b3"], ancestry);

        Assert.Null(pick.Commit);
        Assert.True(pick.IsUnordered);
    }
}
