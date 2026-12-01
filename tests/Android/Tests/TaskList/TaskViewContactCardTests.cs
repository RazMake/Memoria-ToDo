using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Android.TaskList.Tests;

/// <summary>
/// A long press on a mention asks for the contact's card: the model gives the card's content, read once, and the view shows it.
/// What each field's label and value say is Contacts' tests; these check what Task View passes on and when.
/// </summary>
[Unit]
public sealed class TaskViewModel_showing_contact_cards
{
    private readonly TaskViewTestServices _services = new();
    private readonly List<ContactDetails> _cards = [];

    public TaskViewModel_showing_contact_cards() => _services.UseContacts(
        ContactFiles.Person("ana", "Ana Pop", ("alias", "anap"), ("title", "Engineer"), ("location", "Cluj")),
        TaskViewTestServices.Bob());

    private TaskViewModel StartedModel()
    {
        var model = _services.Model();
        model.CardRequested += (_, card) => _cards.Add(card);
        model.Start(action => action(), false);
        return model;
    }

    [Fact]
    public void gives_the_contacts_name_as_the_heading_and_its_groups_heading()
    {
        using var model = StartedModel();

        model.ShowContactCard(ContactAddress.Of("ana"));

        var card = Assert.Single(_cards);
        Assert.Equal(("Ana Pop", "Team"), (card.Heading, card.GroupHeading));
    }

    [Fact]
    public void gives_the_common_fields_that_have_a_value_and_every_field_for_show_all_details()
    {
        using var model = StartedModel();

        model.ShowContactCard(ContactAddress.Of("ana"));

        var card = Assert.Single(_cards);
        Assert.Equal(["Alias", "Title"], card.CardFields(false).Select(field => field.Label));
        Assert.Equal(["anap"], card.CardFields(false)[0].Values.Select(value => value.Text));
        Assert.Contains("Location", card.CardFields(true).Select(field => field.Label));
        Assert.DoesNotContain("Full name", card.CardFields(true).Select(field => field.Label));
    }

    [Fact]
    public void gives_the_card_of_the_contact_the_address_names_whichever_case_it_is_written_in()
    {
        using var model = StartedModel();

        model.ShowContactCard(ContactAddress.Of("BOB"));

        Assert.Equal("Bob Stan", Assert.Single(_cards).Heading);
    }

    [Fact]
    public void shows_no_card_for_an_address_no_contact_holds_and_logs_nothing_above_debug()
    {
        using var model = StartedModel();

        model.ShowContactCard(ContactAddress.Of("ghost"));

        Assert.Empty(_cards);
        Assert.Empty(model.Message);
        Assert.DoesNotContain(_services.Log.Events, entry => entry.Level > LogEventLevel.Debug);
    }

    [Fact]
    public void shows_no_card_for_an_address_that_is_not_a_contact_address()
    {
        using var model = StartedModel();

        model.ShowContactCard("https://example.com/ana");

        Assert.Empty(_cards);
    }

    [Fact]
    public void rejects_a_null_address()
    {
        using var model = StartedModel();

        Assert.Throws<ArgumentNullException>(() => model.ShowContactCard(null!));
    }

    [Fact]
    public void shows_the_card_when_the_description_view_reports_a_long_press_on_a_mention()
    {
        var task = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna} first");
        using var model = StartedModel();
        model.Expand(task.Id);

        _services.Views.Single().LongPress(ContactAddress.Of("ana"));

        Assert.Equal("Ana Pop", Assert.Single(_cards).Heading);
        Assert.Empty(_services.Browser.Opened);
    }

    [Fact]
    public void does_nothing_when_the_description_view_reports_a_long_press_on_any_other_link()
    {
        var task = _services.Add("Plan", "See [site](https://example.com/)");
        var other = _services.Add("Other");
        using var model = StartedModel();
        model.Expand(task.Id);

        var view = _services.Views.Single();
        view.LongPress("https://example.com/");
        view.LongPress(_services.Tasks.LinkAddress(other.Id));

        Assert.Empty(_cards);
        Assert.Empty(_services.Browser.Opened);
        Assert.Equal(task.Id, model.ExpandedTask!.Id);
    }

    [Fact]
    public void ignores_a_long_press_from_a_description_view_that_was_released()
    {
        var task = _services.Add("Plan", $"Ask {TaskViewTestServices.OldAna} first");
        using var model = StartedModel();
        model.Expand(task.Id);
        var view = _services.Views.Single();

        model.Stop();
        view.LongPress(ContactAddress.Of("ana"));

        Assert.Empty(_cards);
    }
}
