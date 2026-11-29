using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Which repository paths a change to starts a data type or mention templates sync, and where the contact files live.</summary>
[Unit]
public sealed class FileRulesAffectsDataTypesTests
{
    private readonly ContactsFixture f = new();

    [Theory]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/careerPaths.json")]
    [InlineData("autocomplete/contacts/dataTypes/mentionTemplates.json")]
    public void Affects_each_data_type_file_and_the_templates_file(string path)
    {
        Assert.True(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData("autocomplete")]
    [InlineData("autocomplete/contacts")]
    [InlineData("autocomplete/contacts/dataTypes")]
    public void Affects_the_folders_above_those_files(string path)
    {
        Assert.True(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData("autocomplete/contacts/team.json")]
    [InlineData("autocomplete/contacts/me.json")]
    [InlineData("autocomplete/contacts/dataTypes/other.json")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.txt")]
    [InlineData("autocomplete/contacts/dataTypes/sub")]
    [InlineData("autocomplete/contacts/dataTypes/sub/pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.json/child")]
    [InlineData("autocomplete/contacts/sub")]
    [InlineData("autocomplete/tasks.json")]
    [InlineData("autocomplete/tasks")]
    [InlineData("tasks/todo.json")]
    [InlineData("images/photo.png")]
    [InlineData("settings.json")]
    [InlineData("tags.json")]
    [InlineData("tasks")]
    [InlineData(".git")]
    [InlineData(".git/HEAD")]
    [InlineData(".git/autocomplete/contacts/dataTypes/pronouns.json")]
    [InlineData("README.md")]
    [InlineData("other/autocomplete/contacts/dataTypes")]
    public void Does_not_affect_other_paths(string path)
    {
        Assert.False(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData("Autocomplete")]
    [InlineData("autocomplete/Contacts")]
    [InlineData("autocomplete/contacts/DataTypes")]
    [InlineData("autocomplete/contacts/dataTypes/Pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.JSON")]
    [InlineData("autocomplete/contacts/dataTypes/MentionTemplates.json")]
    public void Matches_the_case_of_the_names_as_holds_does(string path)
    {
        Assert.False(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData("/autocomplete/contacts/dataTypes")]
    [InlineData("C:/autocomplete/contacts/dataTypes/pronouns.json")]
    [InlineData("./autocomplete/contacts/dataTypes")]
    [InlineData("autocomplete/./contacts")]
    [InlineData("autocomplete/../autocomplete/contacts/dataTypes")]
    [InlineData("..")]
    public void Rejects_a_rooted_or_dotted_path(string path)
    {
        Assert.Throws<ArgumentException>(() => f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Fact]
    public void Names_the_folder_that_holds_every_contact_file()
    {
        Assert.Equal("autocomplete/contacts", f.Rules.FolderName);
    }
}
