using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// The <c>Memoria-Synced-Peer: &lt;branch&gt; &lt;sha&gt;</c> trailer an import commit carries, and the commit message that holds it
/// (docs/architecture/multi-app-sync.md, "Shared .autocomplete/ files sync two-way across branches without ping-pong").
/// </summary>
[Unit]
public sealed class PeerTrailerTests
{
    private static readonly string Sha = new('a', 40);
    private static readonly string Other = new('b', 40);
    private const string Obsidian = "memoria-obsidian";

    [Fact]
    public void An_import_message_is_the_subject_a_blank_line_and_the_trailer_naming_the_sibling_tip() =>
        Assert.Equal($"Import .autocomplete/ from memoria-obsidian\n\nMemoria-Synced-Peer: memoria-obsidian {Sha}", PeerTrailer.ImportMessage(Obsidian, Sha));

    [Fact]
    public void Reads_back_the_sha_of_the_trailer_an_import_message_carries() =>
        Assert.Equal(Sha, PeerTrailer.ShaOf(PeerTrailer.ImportMessage(Obsidian, Sha), Obsidian));

    [Fact]
    public void Reads_the_trailer_of_a_message_that_ends_with_a_newline() =>
        Assert.Equal(Sha, PeerTrailer.ShaOf(PeerTrailer.ImportMessage(Obsidian, Sha) + "\n", Obsidian));

    [Fact]
    public void Reads_the_trailer_from_the_block_after_a_longer_body() =>
        Assert.Equal(Sha, PeerTrailer.ShaOf($"Subject\n\nSome words about it.\n\nSigned-off-by: A <a@example.org>\nMemoria-Synced-Peer: memoria-obsidian {Sha}\n", Obsidian));

    [Fact]
    public void Ignores_a_trailer_for_another_branch() =>
        Assert.Null(PeerTrailer.ShaOf($"Subject\n\nMemoria-Synced-Peer: memoria-todo {Sha}", Obsidian));

    [Fact]
    public void Does_not_take_a_branch_whose_name_only_starts_like_the_wanted_one() =>
        Assert.Null(PeerTrailer.ShaOf($"Subject\n\nMemoria-Synced-Peer: memoria-obsidian-old {Sha}", Obsidian));

    [Fact]
    public void Reads_the_one_trailer_for_the_branch_among_trailers_for_others() =>
        Assert.Equal(Sha, PeerTrailer.ShaOf($"Subject\n\nMemoria-Synced-Peer: memoria-todo {Other}\nMemoria-Synced-Peer: memoria-obsidian {Sha}", Obsidian));

    [Fact]
    public void Reads_the_last_trailer_when_one_branch_has_several() =>
        Assert.Equal(Other, PeerTrailer.ShaOf($"Subject\n\nMemoria-Synced-Peer: memoria-obsidian {Sha}\nMemoria-Synced-Peer: memoria-obsidian {Other}", Obsidian));

    [Fact]
    public void A_message_without_a_trailer_has_no_sha() =>
        Assert.Null(PeerTrailer.ShaOf("Sync from Laptop\n\nMerge origin/memoria-todo", Obsidian));

    [Theory]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian not-a-sha")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian aaaa")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa extra")]
    [InlineData("Memoria-Synced-Peer:memoria-obsidian aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("Memoria-Synced-Peer memoria-obsidian aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("memoria-synced-peer: memoria-obsidian aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian gggggggggggggggggggggggggggggggggggggggg")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("Memoria-Synced-Peer: Memoria-Obsidian aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("Memoria-Synced-Peer: memoria-obsidian\taaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void Ignores_a_malformed_trailer_line(string line) =>
        Assert.Null(PeerTrailer.ShaOf($"Subject\n\n{line}", Obsidian));

    [Fact]
    public void A_line_in_the_subject_paragraph_is_not_a_trailer() =>
        Assert.Null(PeerTrailer.ShaOf($"Memoria-Synced-Peer: memoria-obsidian {Sha}", Obsidian));

    [Fact]
    public void A_trailer_followed_by_another_paragraph_is_not_in_the_trailer_block() =>
        Assert.Null(PeerTrailer.ShaOf($"Subject\n\nMemoria-Synced-Peer: memoria-obsidian {Sha}\n\nMore words.", Obsidian));
}
