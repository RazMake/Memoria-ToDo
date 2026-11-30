using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Rendering;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>
/// A mention's text as the apps show it: Contacts' live text, or the stored text when Contacts has none, in a title or a description.
/// Which text is a mention is Rendering's; the tests that need a mention give it literally.
/// </summary>
[Unit]
public class LiveMentionsTests
{
    private const string AnaOld = "[Old Name](contact:ana \"{fullName}\")";

    private readonly ContactsFixture f = new();

    public LiveMentionsTests()
    {
        f.Seed(ContactsFixture.TemplatesFile, ContactFiles.Templates("{fullName}", "{firstName}"));
        f.SeedGroup("team", 1000,
            ContactFiles.Person("ana", "Ana Pop", ("firstName", "Ana"), ("title", "Engineer"), ("alias", "anap")),
            ContactFiles.Person("bob", "Bob Stan"));
        f.Load();
    }

    private static Mention Chip(string address = "contact:ana", string template = "{fullName}", string stored = "Old Name") =>
        new(0, 1, address, template, stored);

    // TextOf

    [Fact]
    public void Gives_the_contacts_live_text_in_the_mentions_template_not_the_stored_text()
    {
        Assert.Equal("Ana Pop (Engineer)", LiveMentions.TextOf(f.Contacts, Chip(template: "{fullName} ({title})")));
    }

    [Fact]
    public void Gives_the_stored_text_when_no_contact_has_the_address()
    {
        Assert.Equal("Zed Old", LiveMentions.TextOf(f.Contacts, Chip(address: "contact:zed", stored: "Zed Old")));
    }

    [Fact]
    public void Gives_the_stored_text_when_the_address_is_not_a_contact_address()
    {
        Assert.Equal("Old Name", LiveMentions.TextOf(f.Contacts, Chip(address: "https://example.com")));
    }

    [Fact]
    public void Gives_the_stored_text_when_the_template_is_not_valid()
    {
        Assert.Equal("Ana Old", LiveMentions.TextOf(f.Contacts, Chip(template: "{nope}", stored: "Ana Old")));
    }

    [Fact]
    public void Gives_the_stored_text_when_the_address_names_a_name_two_contacts_share()
    {
        f.Repository.Update(f.Clone, () =>
        {
            f.SeedGroup("team", 1000, ContactFiles.Person("cy", "Cy One"));
            f.SeedGroup("extra", 2000, ContactFiles.Person("cy", "Cy Two"));
        });

        Assert.Equal("Cy Old", LiveMentions.TextOf(f.Contacts, Chip(address: "contact:cy", stored: "Cy Old")));
    }

    [Fact]
    public void Gives_the_stored_text_when_there_is_no_repository()
    {
        f.Repository.Select(null);

        Assert.Equal("Old Name", LiveMentions.TextOf(f.Contacts, Chip()));
    }

    [Fact]
    public void Gives_the_live_text_as_Markdown_with_each_value_escaped_and_the_stored_text_as_written()
    {
        f.Repository.Update(f.Clone, () => f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana *QA*", ("alias", "anap"))));

        var live = LiveMentions.TextOf(f.Contacts, Chip(template: "{fullName} (_{alias}_)"));
        var stored = LiveMentions.TextOf(f.Contacts, Chip(address: "contact:zed", stored: "Zed \\*QA\\* (_zz_)"));

        Assert.Equal("Ana \\*QA\\* (_anap_)", live);
        Assert.Equal("Zed \\*QA\\* (_zz_)", stored);
    }

    [Fact]
    public void Rejects_null_contacts_or_a_null_mention_for_the_text_of_a_mention()
    {
        Assert.Throws<ArgumentNullException>(() => LiveMentions.TextOf(null!, Chip()));
        Assert.Throws<ArgumentNullException>(() => LiveMentions.TextOf(f.Contacts, null!));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Rejects_null_contacts_or_null_Markdown_when_swapping_the_text_of_mentions(bool title)
    {
        Assert.Throws<ArgumentNullException>(() => LiveMentions.Of(null!, AnaOld, title));
        Assert.Throws<ArgumentNullException>(() => LiveMentions.Of(f.Contacts, null!, title));
    }

    // Of

    [Fact]
    public void Swaps_a_titles_mention_for_the_contacts_current_text()
    {
        Assert.Equal("Call [Ana Pop](contact:ana \"{fullName}\") today", LiveMentions.Of(f.Contacts, $"Call {AnaOld} today", title: true));
    }

    [Fact]
    public void Swaps_every_mention_in_a_description_for_the_contacts_current_text()
    {
        var shown = LiveMentions.Of(f.Contacts, $"Ask {AnaOld}.\n\nThen {AnaOld}.", title: false);

        Assert.Equal("Ask [Ana Pop](contact:ana \"{fullName}\").\n\nThen [Ana Pop](contact:ana \"{fullName}\").", shown);
    }

    [Fact]
    public void Gives_each_mention_the_text_of_its_own_template()
    {
        var shown = LiveMentions.Of(f.Contacts, "[x](contact:ana \"{firstName}\") and [y](contact:bob \"{fullName}\")", title: true);

        Assert.Equal("[Ana](contact:ana \"{firstName}\") and [Bob Stan](contact:bob \"{fullName}\")", shown);
    }

    [Fact]
    public void Keeps_the_stored_text_of_a_mention_Contacts_has_no_text_for()
    {
        const string text = "Call [Old Name](contact:gone \"{fullName}\") today and [Bad](contact:ana \"{nope}\")";

        Assert.Equal(text, LiveMentions.Of(f.Contacts, text, title: true));
    }

    [Fact]
    public void Leaves_text_with_no_mention_unchanged()
    {
        const string text = "Call **Ana** [site](https://example.com) today";

        Assert.Equal(text, LiveMentions.Of(f.Contacts, text, title: true));
        Assert.Equal(text, LiveMentions.Of(f.Contacts, text, title: false));
    }

    [Fact]
    public void Reads_a_title_as_inline_Markdown_only_and_a_description_as_blocks()
    {
        var indented = $"    {AnaOld}";

        Assert.Equal("    [Ana Pop](contact:ana \"{fullName}\")", LiveMentions.Of(f.Contacts, indented, title: true));
        Assert.Equal(indented, LiveMentions.Of(f.Contacts, indented, title: false));
    }

    [Fact]
    public void Gives_the_text_a_contact_has_after_it_changes()
    {
        f.Repository.Update(f.Clone, () => f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana Maria Pop")));

        Assert.Equal("[Ana Maria Pop](contact:ana \"{fullName}\")", LiveMentions.Of(f.Contacts, AnaOld, title: true));
    }

    [Fact]
    public void Puts_the_contacts_text_in_as_Markdown_with_nothing_added_to_it()
    {
        f.Repository.Update(f.Clone, () => f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana *QA*", ("firstName", "Ana"))));

        var shown = LiveMentions.Of(f.Contacts, "[Old](contact:ana \"{fullName} (_{firstName}_)\")", title: false);

        Assert.Equal("[Ana \\*QA\\* (_Ana_)](contact:ana \"{fullName} (_{firstName}_)\")", shown);
    }
}
