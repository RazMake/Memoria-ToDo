using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>What screens call each contact field, and which fields a contact card shows by default.</summary>
[Unit]
public sealed class ContactFieldLabelTests
{
    [Theory]
    [InlineData("alias", "Alias")]
    [InlineData("employeeId", "Employee ID")]
    [InlineData("fullName", "Full name")]
    [InlineData("firstName", "First name")]
    [InlineData("nickname", "Nickname")]
    [InlineData("title", "Title")]
    [InlineData("location", "Location")]
    [InlineData("levelId", "Level")]
    [InlineData("workingType", "Working type")]
    [InlineData("pronounsKey", "Pronouns")]
    [InlineData("careerPathKey", "Career path")]
    [InlineData("reportsTo", "Reports to")]
    [InlineData("dayStartTime", "Day start time")]
    [InlineData("levelStartDate", "Level start date")]
    [InlineData("teamMemberSince", "Team member since")]
    [InlineData("exitDate", "Exit date")]
    public void Labels_each_field_in_plain_words(string name, string label)
    {
        Assert.Equal(label, ContactFields.All.Single(field => field.Name == name).Label);
    }

    [Fact]
    public void Marks_only_alias_title_pronouns_career_path_and_reports_to_as_common()
    {
        var common = ContactFields.All.Where(field => field.IsCommon).Select(field => field.Name);

        Assert.Equal(["alias", "title", "pronounsKey", "careerPathKey", "reportsTo"], common);
    }
}
