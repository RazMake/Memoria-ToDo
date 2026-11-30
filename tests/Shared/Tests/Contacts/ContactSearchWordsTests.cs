using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>
/// What the words of a search box mean: a word that starts with "@" names a contact when the rest of it finds one, through Contacts' alias-then-ID lookup,
/// and then needs a mention of that contact in the task; every other word is a plain word for Tasks' search. Tasks' own matching is tested there.
/// </summary>
[Unit]
public class ContactSearchWordsTests
{
    private const string Ana = "[Old Name](contact:ana \"{fullName}\")";
    private const string AnaUpper = "[Old Name](contact:ANA \"{fullName}\")";
    private const string AnaOtherText = "[Somebody Else](contact:ana \"{firstName}\")";
    private const string AnaTwin = "[Ana Pop](contact:ana2 \"{fullName}\")";
    private const string Bob = "[Bob Stan](contact:bob \"{fullName}\")";

    private readonly ContactsFixture f = new();

    public ContactSearchWordsTests()
    {
        f.SeedGroup("team", 1000,
            ContactFiles.Person("ana", "Ana Pop", ("alias", "anap")),
            ContactFiles.Person("ana2", "Ana Pop", ("alias", "anap2")),
            ContactFiles.Person("bob", "Bob Stan"),
            ContactFiles.Person("cy", "Cy One", ("alias", "twin")),
            ContactFiles.Person("dee", "Dee Two", ("alias", "twin")));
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
    public void Names_a_contact_by_its_ID_when_no_alias_matches()
    {
        Assert.True(Search("@bob").NamesContacts);
        Assert.True(Search("@ana").NamesContacts);
    }

    [Fact]
    public void Names_a_contact_ignoring_the_case_of_the_alias_and_of_the_ID()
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
        f.Repository.Update(f.Clone, () => f.SeedGroup("team", 1000, ContactFiles.Person("ana", "Ana Pop", ("alias", "anita"))));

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
    public void Matches_by_the_ID_in_the_mentions_address_ignoring_its_case()
    {
        Assert.True(Search("@anap").MentionsAll($"Call {AnaUpper}", ""));
    }

    [Fact]
    public void Matches_a_contact_named_by_its_ID_as_by_its_alias()
    {
        Assert.True(Search("@ana").MentionsAll($"Call {Ana}", ""));
        Assert.False(Search("@ana").MentionsAll($"Call {Bob}", ""));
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
    public void Writes_the_word_for_a_contact_with_an_alias_as_an_at_sign_and_the_alias()
    {
        Assert.Equal("@anap", ContactSearch.WordFor(new Contact("ana", "Ana Pop", Alias: "anap")));
    }

    [Fact]
    public void Writes_the_word_for_a_contact_with_no_alias_as_an_at_sign_and_the_ID()
    {
        Assert.Equal("@bob", ContactSearch.WordFor(new Contact("bob", "Bob Stan")));
        Assert.Equal("@bob", ContactSearch.WordFor(new Contact("bob", "Bob Stan", Alias: "")));
    }

    [Fact]
    public void Reads_back_the_word_it_writes_as_the_same_contact()
    {
        var ana = f.Contacts.Find("ana")!;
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
