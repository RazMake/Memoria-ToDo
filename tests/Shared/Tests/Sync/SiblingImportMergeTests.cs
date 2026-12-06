using System.Text;
using System.Text.Json;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Sync.Tests;

/// <summary>
/// The per-file merge of an import (docs/architecture/sync.md, "`.autocomplete/` files cross between the two apps' branches",
/// steps 5 and 6): the sibling's files go through Contacts' merge as the remote, over the base and this branch's files, and
/// only the files Contacts holds are read.
/// </summary>
[Unit]
public sealed class SiblingImportMergeTests
{
    private const string Team = ".autocomplete/contacts/team.json";
    private const string Pronouns = ".autocomplete/dataTypes/pronouns.json";
    private const string Task = "tasks/t1.json";
    private const string Templates = ".autocomplete/expandTemplates/x.json";
    private const string Note = "notes/vault.md";
    private const string Unreadable = FakeContactFileRules.Unreadable;

    private static FakeContactFileRules Contacts()
    {
        var contacts = new FakeContactFileRules();
        contacts.Hold(Team, Pronouns);
        return contacts;
    }

    private static Dictionary<string, byte[]> Files(params (string Path, string Text)[] files) =>
        files.ToDictionary(file => file.Path, file => Encoding.UTF8.GetBytes(file.Text), StringComparer.Ordinal);

    private static string? Text(ImportMergeResult result, string path) =>
        result.Changes[path] is { } bytes ? Encoding.UTF8.GetString(bytes) : null;

    [Fact]
    public void Merges_each_contact_file_with_the_base_as_common_this_branch_as_local_and_the_sibling_as_remote()
    {
        var contacts = Contacts();

        var result = SiblingImportMerge.Run(contacts, Files((Team, "b"), (Pronouns, "b2")), Files((Team, "l"), (Pronouns, "l2")), Files((Team, "s"), (Pronouns, "s2")));

        Assert.Equal("b|l|s", Text(result, Team));
        Assert.Equal("b2|l2|s2", Text(result, Pronouns));
        Assert.False(result.NothingNew);
        Assert.Null(result.Unreadable);
    }

    [Fact]
    public void Merges_with_no_common_version_when_the_base_has_no_files()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files(), Files((Team, "l")), Files((Team, "s")));

        Assert.Equal("-|l|s", Text(result, Team));
    }

    [Fact]
    public void Keeps_a_file_only_the_sibling_added()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files(), Files(), Files((Team, "s")));

        Assert.Equal("-|-|s", Text(result, Team));
    }

    [Fact]
    public void Keeps_no_change_for_a_file_only_this_branch_added()
    {
        var contacts = Contacts();
        contacts.MergeWith = (_, _, local, _) => local;

        var result = SiblingImportMerge.Run(contacts, Files((Pronouns, "p")), Files((Team, "l"), (Pronouns, "p")), Files((Pronouns, "p2")));

        Assert.DoesNotContain(Team, result.Changes.Keys);
    }

    [Fact]
    public void Deletes_a_file_when_contacts_merge_returns_nothing()
    {
        var contacts = Contacts();
        contacts.MergeWith = (_, _, _, _) => null;

        var result = SiblingImportMerge.Run(contacts, Files((Team, "b")), Files((Team, "b")), Files());

        Assert.True(result.Changes.ContainsKey(Team));
        Assert.Null(result.Changes[Team]);
    }

    [Fact]
    public void Reports_no_change_for_a_file_when_the_merge_gives_what_this_branch_has()
    {
        var contacts = Contacts();
        contacts.MergeWith = (_, _, local, _) => local;

        var result = SiblingImportMerge.Run(contacts, Files((Team, "b")), Files((Team, "l")), Files((Team, "s")));

        Assert.Empty(result.Changes);
        Assert.False(result.NothingNew);
    }

    [Fact]
    public void Never_reads_or_writes_a_file_contacts_does_not_hold()
    {
        var contacts = Contacts();

        var result = SiblingImportMerge.Run(
            contacts,
            Files((Team, "b"), (Task, "b"), (Templates, "b"), (Note, "b")),
            Files((Team, "l"), (Task, "l"), (Templates, "l"), (Note, "l")),
            Files((Team, "s"), (Task, "s2"), (Templates, "s"), (Note, "s"), ("tasks/sibling-only.json", "s")));

        Assert.Equal([Team], contacts.MergedPaths);
        Assert.Equal([Team], result.Changes.Keys);
    }

    [Fact]
    public void Has_nothing_new_when_the_siblings_contact_files_are_the_bases()
    {
        var contacts = Contacts();

        var result = SiblingImportMerge.Run(contacts, Files((Team, "b"), (Pronouns, "p")), Files((Team, "edited locally"), (Pronouns, "p")), Files((Team, "b"), (Pronouns, "p")));

        Assert.True(result.NothingNew);
        Assert.Empty(result.Changes);
        Assert.Empty(contacts.MergedPaths);
    }

    [Fact]
    public void Has_nothing_new_when_the_only_difference_is_in_files_contacts_does_not_hold()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files((Team, "b"), (Note, "old")), Files((Team, "b")), Files((Team, "b"), (Note, "new"), (Templates, "t")));

        Assert.True(result.NothingNew);
    }

    [Fact]
    public void Has_nothing_new_when_neither_the_base_nor_the_sibling_has_a_contact_file()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files(), Files((Team, "l")), Files((Note, "n")));

        Assert.True(result.NothingNew);
        Assert.Empty(result.Changes);
    }

    [Fact]
    public void Has_something_new_when_the_sibling_changed_added_or_deleted_a_contact_file()
    {
        const string Added = ".autocomplete/contacts/new.json";
        var basis = Files((Team, "b"), (Pronouns, "p"));
        var holdsAdded = Contacts();
        holdsAdded.Hold(Added);

        Assert.False(SiblingImportMerge.Run(Contacts(), basis, basis, Files((Team, "s"), (Pronouns, "p"))).NothingNew);
        Assert.False(SiblingImportMerge.Run(holdsAdded, basis, basis, Files((Team, "b"), (Pronouns, "p"), (Added, "n"))).NothingNew);
        Assert.False(SiblingImportMerge.Run(Contacts(), basis, basis, Files((Team, "b"))).NothingNew);
    }

    [Fact]
    public void Has_something_new_when_the_sibling_has_contact_files_and_there_is_no_base()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files(), Files(), Files((Team, "s")));

        Assert.False(result.NothingNew);
    }

    [Theory]
    [InlineData("base")]
    [InlineData("local")]
    [InlineData("sibling")]
    public void Stops_with_the_unreadable_file_and_no_change_when_a_version_cannot_be_read(string side)
    {
        string Pick(string name, string text) => name == side ? Unreadable : text;

        var result = SiblingImportMerge.Run(
            Contacts(),
            Files((Team, Pick("base", "b")), (Pronouns, "p")),
            Files((Team, Pick("local", "l")), (Pronouns, "p")),
            Files((Team, Pick("sibling", "s")), (Pronouns, "p2")));

        Assert.Equal(Team, result.Unreadable!.RelativePath);
        Assert.Empty(result.Changes);
    }

    [Fact]
    public void Reports_a_file_the_sibling_wrote_for_a_newer_app_as_needing_a_newer_app()
    {
        var contacts = Contacts();
        contacts.MergeWith = (_, _, _, _) =>
            throw Assert.Throws<InvalidDataException>(() => JsonFile.RequireVersion(JsonDocument.Parse("{\"version\":99}").RootElement, 1));

        var result = SiblingImportMerge.Run(contacts, Files((Team, "b")), Files((Team, "l")), Files((Team, "s")));

        Assert.Equal(Team, result.Unreadable!.RelativePath);
        Assert.True(result.Unreadable.RequiresUpdate);
        Assert.Empty(result.Changes);
    }

    [Fact]
    public void Reports_an_unreadable_file_with_the_failures_message_and_not_as_needing_a_newer_app()
    {
        var result = SiblingImportMerge.Run(Contacts(), Files((Team, "b")), Files((Team, Unreadable)), Files((Team, "s")));

        Assert.Equal(Team, result.Unreadable!.RelativePath);
        Assert.Contains("The contact file can't be read.", result.Unreadable.Reason);
        Assert.False(result.Unreadable.RequiresUpdate);
    }
}
