using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>
/// What the words of a search box mean: a word that starts with "@" names a contact when the rest of it finds one, through Contacts' alias lookup,
/// and then needs a mention of that contact in the task; every other word is a plain word for Tasks' search. Tasks' own matching is tested there.
/// </summary>
[Unit]
public class ContactSearchWordsTests
{
    private const string Ana = "[Old Name](contact:anap \"{fullName}\")";
    private const string AnaUpper = "[Old Name](contact:ANAP \"{fullName}\")";
    private const string AnaOtherText = "[Somebody Else](contact:anap \"{firstName}\")";
    private const string AnaTwin = "[Ana Pop](contact:anap2 \"{fullName}\")";
    private const string Bob = "[Bob Stan](contact:bob \"{fullName}\")";

    private readonly ContactsFixture f = new();

    public ContactSearchWordsTests()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("anap", "Ana Pop", ("employeeId", "E-1")),
            ContactFiles.Person("anap2", "Ana Pop"),
            ContactFiles.Person("bob", "Bob Stan"),
            ContactFiles.Person("twin", "Cy One"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("TWIN", "Dee Two"));
        f.Load();
    }

    private ContactSearch Search(string text) => ContactSearch.Of(f.Contacts, text);

    // Of: which words name a contact

    [Fact]
    public void Splits_the_plain_words_from_the_at_words_and_joins_the_plain_ones_with_single_spaces()
    {
        var search = Search("budget  @anap\tcall\n@bob");

        Assert.Equal("budget call", search.Words);
        Assert.True(search.NamesContacts);
    }

    [Fact]
    public void Gives_no_words_and_names_no_contact_for_an_empty_or_blank_search()
    {
        foreach (var text in new[] { "", "   ", "\t\n" })
        {
            var search = Search(text);

            Assert.Equal("", search.Words);
            Assert.False(search.NamesContacts);
        }
    }

    [Fact]
    public void Gives_no_plain_words_when_every_word_names_a_contact()
    {
        var search = Search("@anap @bob");

        Assert.Equal("", search.Words);
        Assert.True(search.NamesContacts);
    }

    [Fact]
    public void Names_a_contact_by_its_alias()
    {
        Assert.True(Search("@anap").NamesContacts);
    }

    [Fact]
    public void Does_not_name_a_contact_by_its_employee_ID()
    {
        var search = Search("@E-1");

        Assert.Equal("@E-1", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Names_a_contact_ignoring_the_case_of_the_alias()
    {
        Assert.True(Search("@ANAP").NamesContacts);
        Assert.True(Search("@BOB").NamesContacts);
    }

    [Fact]
    public void Keeps_a_word_that_finds_no_contact_as_a_plain_word()
    {
        var search = Search("@nobody mail");

        Assert.Equal("@nobody mail", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Keeps_a_bare_at_sign_as_a_plain_word()
    {
        var search = Search("@");

        Assert.Equal("@", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Keeps_a_name_two_contacts_share_as_a_plain_word()
    {
        var search = Search("@twin");

        Assert.Equal("@twin", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Keeps_a_word_without_an_at_sign_as_a_plain_word_even_when_it_is_a_contacts_alias()
    {
        var search = Search("anap");

        Assert.Equal("anap", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Keeps_every_at_word_as_a_plain_word_while_there_is_no_repository()
    {
        f.Repository.Select(null);

        var search = Search("@anap");

        Assert.Equal("@anap", search.Words);
        Assert.False(search.NamesContacts);
    }

    [Fact]
    public void Reads_the_contacts_as_they_are_when_the_search_is_made()
    {
        f.Repository.Update(f.Clone, () => f.SeedGroup("team", 1000, ContactFiles.Person("anita", "Ana Pop")));

        Assert.Equal("@anap", Search("@anap").Words);
        Assert.True(Search("@anita").NamesContacts);
    }

    [Fact]
    public void Rejects_null_contacts_or_a_null_search()
    {
        Assert.Throws<ArgumentNullException>(() => ContactSearch.Of(null!, "@anap"));
        Assert.Throws<ArgumentNullException>(() => ContactSearch.Of(f.Contacts, null!));
    }

    // MentionsAll: which tasks match

    [Fact]
    public void Matches_a_task_with_a_mention_of_the_named_contact_in_the_title()
    {
        var search = Search("@anap");

        Assert.True(search.MentionsAll($"Call {Ana} today", ""));
        Assert.False(search.MentionsAll($"Call {Bob} today", ""));
        Assert.False(search.MentionsAll("Call nobody", ""));
    }

    [Fact]
    public void Matches_a_task_with_a_mention_of_the_named_contact_in_the_description()
    {
        Assert.True(Search("@anap").MentionsAll("Plan", $"Ask {Ana} first"));
    }

    [Fact]
    public void Matches_a_mention_whatever_its_stored_text_and_template()
    {
        Assert.True(Search("@anap").MentionsAll($"Call {AnaOtherText} today", ""));
    }

    [Fact]
    public void Matches_by_the_alias_in_the_mentions_address_ignoring_its_case()
    {
        Assert.True(Search("@anap").MentionsAll($"Call {AnaUpper}", ""));
    }

    [Fact]
    public void Does_not_match_a_mention_by_the_contacts_employee_ID()
    {
        Assert.False(Search("@anap").MentionsAll("Call [Ana](contact:E-1 \"{fullName}\")", ""));
    }

    [Fact]
    public void Does_not_match_the_same_text_typed_without_a_mention()
    {
        var search = Search("@anap");

        Assert.False(search.MentionsAll("Call @anap today", ""));
        Assert.False(search.MentionsAll("Call Ana Pop today", ""));
    }

    [Fact]
    public void Does_not_match_a_mention_of_another_contact_with_the_same_text()
    {
        Assert.False(Search("@anap").MentionsAll($"Call {AnaTwin}", ""));
        Assert.True(Search("@anap2").MentionsAll($"Call {AnaTwin}", ""));
    }

    [Fact]
    public void Matches_a_task_that_mentions_the_contact_more_than_once()
    {
        Assert.True(Search("@anap").MentionsAll($"Call {Ana}", $"Ask {Ana}"));
    }

    [Fact]
    public void Needs_a_mention_of_every_named_contact_in_the_title_and_the_description_between_them()
    {
        var search = Search("@anap @bob");

        Assert.True(search.MentionsAll($"Meet {Ana}", $"and {Bob}"));
        Assert.True(search.MentionsAll($"Meet {Ana} and {Bob}", ""));
        Assert.False(search.MentionsAll($"Meet {Ana}", ""));
        Assert.False(search.MentionsAll("", $"Meet {Bob}"));
    }

    [Fact]
    public void Matches_every_task_when_the_search_names_no_contact()
    {
        Assert.True(Search("budget").MentionsAll("Anything", ""));
        Assert.True(Search("@nobody").MentionsAll("Anything", ""));
        Assert.True(Search("").MentionsAll("", ""));
    }

    [Fact]
    public void Does_not_read_a_mention_inside_code_as_a_mention()
    {
        Assert.False(Search("@anap").MentionsAll("Plan", $"`{Ana}`"));
    }

    [Fact]
    public void Rejects_a_null_title_or_description()
    {
        var search = Search("@anap");

        Assert.Throws<ArgumentNullException>(() => search.MentionsAll(null!, ""));
        Assert.Throws<ArgumentNullException>(() => search.MentionsAll("", null!));
    }

    // WordFor

    [Fact]
    public void Writes_the_word_for_a_contact_as_an_at_sign_and_the_alias()
    {
        Assert.Equal("@anap", ContactSearch.WordFor(new Contact("anap", "Ana Pop", EmployeeId: "E-1")));
    }

    [Fact]
    public void Reads_back_the_word_it_writes_as_the_same_contact()
    {
        var ana = f.Contacts.Find("anap")!;
        var bob = f.Contacts.Find("bob")!;

        Assert.True(Search(ContactSearch.WordFor(ana)).MentionsAll($"Call {Ana}", ""));
        Assert.False(Search(ContactSearch.WordFor(ana)).MentionsAll($"Call {Bob}", ""));
        Assert.True(Search(ContactSearch.WordFor(bob)).MentionsAll($"Call {Bob}", ""));
    }

    [Fact]
    public void Rejects_a_null_contact_for_the_word()
    {
        Assert.Throws<ArgumentNullException>(() => ContactSearch.WordFor(null!));
    }
}
