using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Where each old-layout contact file belongs now, which Sync uses to move it.</summary>
[Unit]
public sealed class FileRulesCurrentPathOfTests
{
    private readonly ContactsFixture f = new();

    [Theory]
    [InlineData("autocomplete/contacts/team.json", ".autocomplete/contacts/team.json")]
    [InlineData("autocomplete/contacts/ex-team.json", ".autocomplete/contacts/ex-team.json")]
    [InlineData("autocomplete/contacts/Friends.json", ".autocomplete/contacts/Friends.json")]
    [InlineData("autocomplete/contacts/dataTypes.json", ".autocomplete/contacts/dataTypes.json")]
    public void Maps_an_old_group_file_to_the_same_group_in_the_new_contacts_folder(string old, string current)
    {
        Assert.Equal(current, f.Rules.CurrentPathOf(old));
    }

    [Fact]
    public void Maps_the_me_file()
    {
        Assert.Equal(".autocomplete/contacts/me.json", f.Rules.CurrentPathOf("autocomplete/contacts/me.json"));
    }

    [Theory]
    [InlineData("autocomplete/contacts/dataTypes/careerPaths.json", ".autocomplete/dataTypes/careerPaths.json")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.json", ".autocomplete/dataTypes/pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/mentionTemplates.json", ".autocomplete/dataTypes/mentionTemplates.json")]
    public void Maps_each_known_data_type_file_and_the_templates_file_to_the_new_dataTypes_folder(string old, string current)
    {
        Assert.Equal(current, f.Rules.CurrentPathOf(old));
    }

    [Theory]
    [InlineData("autocomplete/contacts/dataTypes/other.json")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.txt")]
    [InlineData("autocomplete/contacts/dataTypes/sub/pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/Pronouns.json")]
    [InlineData("autocomplete/contacts/sub/team.json")]
    [InlineData("autocomplete/contacts/team.txt")]
    [InlineData("autocomplete/contacts/team.JSON")]
    [InlineData("autocomplete/contacts")]
    [InlineData("autocomplete/contacts/dataTypes")]
    [InlineData("autocomplete/notes.md")]
    [InlineData("autocomplete/team.json")]
    [InlineData("tasks/todo.json")]
    [InlineData("tasks/autocomplete/contacts/team.json")]
    [InlineData("settings.json")]
    [InlineData("README.md")]
    public void Maps_nothing_else_so_those_files_stay_where_they_are(string path)
    {
        Assert.Null(f.Rules.CurrentPathOf(path));
    }

    [Theory]
    [InlineData(".autocomplete/contacts/team.json")]
    [InlineData(".autocomplete/contacts/me.json")]
    [InlineData(".autocomplete/dataTypes/pronouns.json")]
    [InlineData(".autocomplete/dataTypes/mentionTemplates.json")]
    [InlineData(".autocomplete/expandTemplates/team.json")]
    [InlineData(".autocomplete/dataTypes/other.json")]
    public void Maps_nothing_for_a_path_that_is_already_in_the_new_layout(string path)
    {
        Assert.Null(f.Rules.CurrentPathOf(path));
    }

    [Theory]
    [InlineData("/autocomplete/contacts/team.json")]
    [InlineData("C:/autocomplete/contacts/team.json")]
    [InlineData("./autocomplete/contacts/team.json")]
    [InlineData("autocomplete/./contacts/team.json")]
    [InlineData("autocomplete/../autocomplete/contacts/team.json")]
    [InlineData("..")]
    public void Rejects_a_rooted_or_dotted_path(string path)
    {
        Assert.Throws<ArgumentException>(() => f.Rules.CurrentPathOf(path));
    }

    [Fact]
    public void Maps_only_to_paths_it_holds()
    {
        string[] old =
        [
            "autocomplete/contacts/team.json",
            "autocomplete/contacts/me.json",
            "autocomplete/contacts/dataTypes/careerPaths.json",
            "autocomplete/contacts/dataTypes/pronouns.json",
            "autocomplete/contacts/dataTypes/mentionTemplates.json",
        ];

        Assert.All(old, path => Assert.True(f.Rules.Holds(f.Rules.CurrentPathOf(path)!)));
    }
}
