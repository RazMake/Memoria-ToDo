using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// Which files of a tree are legacy contact files and where they move, as Contacts' rules map them
/// (docs/architecture/sync.md, "Legacy contact files move to .autocomplete/ in every pass").
/// </summary>
[Unit]
public sealed class LegacyContactPathsTests
{
    private static FakeContactFileRules Rules()
    {
        var rules = new FakeContactFileRules();
        rules.Move("autocomplete/contacts/team.json", ".autocomplete/contacts/team.json");
        rules.Move("autocomplete/contacts/me.json", ".autocomplete/contacts/me.json");
        rules.Move("autocomplete/contacts/dataTypes/pronouns.json", ".autocomplete/dataTypes/pronouns.json");
        return rules;
    }

    [Fact]
    public void Lists_each_path_the_rules_move_with_its_new_path()
    {
        var moves = LegacyContactPaths.In(
            ["autocomplete/contacts/team.json", "autocomplete/contacts/dataTypes/pronouns.json"], Rules());

        Assert.Equal(
            [
                new LegacyMove("autocomplete/contacts/dataTypes/pronouns.json", ".autocomplete/dataTypes/pronouns.json"),
                new LegacyMove("autocomplete/contacts/team.json", ".autocomplete/contacts/team.json"),
            ],
            moves);
    }

    [Fact]
    public void Leaves_out_paths_the_rules_do_not_move()
    {
        var moves = LegacyContactPaths.In(
            ["tasks/1.json", ".autocomplete/contacts/team.json", "autocomplete/unknown.json", "autocomplete/contacts/me.json"], Rules());

        Assert.Equal([new LegacyMove("autocomplete/contacts/me.json", ".autocomplete/contacts/me.json")], moves);
    }

    [Fact]
    public void Lists_nothing_for_a_tree_without_legacy_files() =>
        Assert.Empty(LegacyContactPaths.In(["tasks/1.json", ".autocomplete/contacts/team.json"], Rules()));

    [Fact]
    public void Lists_the_moves_in_a_stable_order_whatever_the_order_of_the_paths()
    {
        var forward = LegacyContactPaths.In(["autocomplete/contacts/team.json", "autocomplete/contacts/me.json"], Rules());
        var backward = LegacyContactPaths.In(["autocomplete/contacts/me.json", "autocomplete/contacts/team.json"], Rules());

        Assert.Equal(forward, backward);
    }
}
