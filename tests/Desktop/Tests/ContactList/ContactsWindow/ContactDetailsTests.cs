using System.Globalization;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.ContactList.Tests.ContactsWindow;

/// <summary>What the right side shows for the selected contact while no form is open: which fields, in what words, and where a click goes.</summary>
[Unit]
public class ContactDetailsTests
{
    private readonly ContactServices _services = ContactServices.Typical();

    private ContactDetails DetailsOf(string group, string id, ContactsModel? model = null)
    {
        model ??= _services.Model();
        model.Select(group, id);
        return model.Details!;
    }

    private static ContactDetailField Field(ContactDetails details, string label) => details.Fields.Single(field => field.Label == label);

    [Fact]
    public void Reports_to_shows_the_managers_full_name_and_a_click_selects_the_manager()
    {
        var value = Assert.Single(Field(DetailsOf("team", "bob"), "Reports to").Values);

        Assert.Equal("Ana Pop", value.Text);
        Assert.Same(_services.Member("team", "ana"), value.Contact);
    }

    [Fact]
    public void Reports_to_finds_the_manager_by_ID_too_in_another_group()
    {
        var value = Assert.Single(Field(DetailsOf("team", "ana"), "Reports to").Values);

        Assert.Equal("Razvan Popov", value.Text);
        Assert.Same(_services.Member("me", "razvanp"), value.Contact);
    }

    [Fact]
    public void Direct_reports_lists_the_contacts_who_report_to_this_one_each_a_click_to_select()
    {
        var values = Field(DetailsOf("team", "ana"), "Direct reports").Values;

        var report = Assert.Single(values);
        Assert.Equal("Bob Stan", report.Text);
        Assert.Same(_services.Member("team", "bob"), report.Contact);
    }

    [Fact]
    public void A_click_on_a_manager_selects_that_contact()
    {
        var model = _services.Model();
        var target = Field(DetailsOf("team", "bob", model), "Reports to").Values.Single().Contact!;

        model.Select(target);

        Assert.Equal("ana", model.Selected!.Contact.Alias);
        Assert.Equal("Ana Pop", model.Details!.Heading);
    }

}
