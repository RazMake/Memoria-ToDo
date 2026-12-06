using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Which repository paths a change to starts a data type or mention templates sync, and where the contact files live.</summary>
[Unit]
public sealed class FileRulesAffectsDataTypesTests
{
    private readonly ContactsFixture f = new();

    [Theory]
    [InlineData(".autocomplete/dataTypes/pronouns.json")]
    [InlineData(".autocomplete/dataTypes/careerPaths.json")]
    [InlineData(".autocomplete/dataTypes/mentionTemplates.json")]
    public void Affects_each_data_type_file_and_the_templates_file(string path)
    {
        Assert.True(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData(".autocomplete")]
    [InlineData(".autocomplete/dataTypes")]
    public void Affects_the_folders_above_those_files(string path)
    {
        Assert.True(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData(".autocomplete/contacts/team.json")]
    [InlineData(".autocomplete/contacts/me.json")]
    [InlineData(".autocomplete/contacts")]
    [InlineData(".autocomplete/dataTypes/other.json")]
    [InlineData(".autocomplete/dataTypes/pronouns.txt")]
    [InlineData(".autocomplete/dataTypes/sub")]
    [InlineData(".autocomplete/dataTypes/sub/pronouns.json")]
    [InlineData(".autocomplete/dataTypes/pronouns.json/child")]
    [InlineData(".autocomplete/expandTemplates")]
    [InlineData(".autocomplete/tasks.json")]
    [InlineData("autocomplete")]
    [InlineData("autocomplete/contacts")]
    [InlineData("autocomplete/contacts/dataTypes")]
    [InlineData("autocomplete/contacts/dataTypes/pronouns.json")]
    [InlineData("autocomplete/contacts/dataTypes/mentionTemplates.json")]
    [InlineData("tasks/todo.json")]
    [InlineData("images/photo.png")]
    [InlineData("settings.json")]
    [InlineData("tags.json")]
    [InlineData("tasks")]
    [InlineData(".git")]
    [InlineData(".git/HEAD")]
    [InlineData(".git/.autocomplete/dataTypes/pronouns.json")]
    [InlineData("README.md")]
    [InlineData("other/.autocomplete/dataTypes")]
    public void Does_not_affect_other_paths(string path)
    {
        Assert.False(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData(".Autocomplete")]
    [InlineData(".autocomplete/DataTypes")]
    [InlineData(".autocomplete/dataTypes/Pronouns.json")]
    [InlineData(".autocomplete/dataTypes/pronouns.JSON")]
    [InlineData(".autocomplete/dataTypes/MentionTemplates.json")]
    public void Matches_the_case_of_the_names_as_holds_does(string path)
    {
        Assert.False(f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Theory]
    [InlineData("/.autocomplete/dataTypes")]
    [InlineData("C:/.autocomplete/dataTypes/pronouns.json")]
    [InlineData("./.autocomplete/dataTypes")]
    [InlineData(".autocomplete/./dataTypes")]
    [InlineData(".autocomplete/../.autocomplete/dataTypes")]
    [InlineData("..")]
    public void Rejects_a_rooted_or_dotted_path(string path)
    {
        Assert.Throws<ArgumentException>(() => f.Rules.AffectsDataTypesOrTemplates(path));
    }

    [Fact]
    public void Names_the_folder_that_holds_every_contact_file()
    {
        Assert.Equal(".autocomplete", f.Rules.FolderName);
    }
}
