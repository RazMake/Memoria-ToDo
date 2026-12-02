using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Platform;
using Memoria.ToDo.Testing;
using Serilog.Events;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>
/// The "@" list's choices for one field: up to seven contacts from Contacts' search, the template cycle that starts on the template used last,
/// the header's text, the mention to insert, and moving the used template first. Tested over the real Contacts on fake files.
/// </summary>
[Unit]
public class MentionChoicesTests
{
    private const string FullName = "{fullName}";
    private const string WithTitle = "{fullName} ({title})";
    private const string FirstName = "{firstName}";
    private const string TemplatesFile = ContactsFixture.TemplatesFile;
    private const string MoveFailedWords = "The mention format wasn't moved first: ";

    private static readonly Contact Ana = new("ana", "Ana Pop", FirstName: "Ana", Title: "Engineer");

    private readonly ContactsFixture f = new();
    private readonly InMemoryLogSink log = new();
    private readonly MentionChoices choices;

    public MentionChoicesTests()
    {
        f.Seed(TemplatesFile, ContactFiles.Templates(FullName, WithTitle, FirstName));
        f.SeedGroup("team", 1000,
            ContactFiles.Person("ana", "Ana Pop", ("firstName", "Ana"), ("title", "Engineer")),
            ContactFiles.Person("pa", "Person A"), ContactFiles.Person("pb", "Person B"), ContactFiles.Person("pc", "Person C"),
            ContactFiles.Person("pd", "Person D"), ContactFiles.Person("pe", "Person E"), ContactFiles.Person("pf", "Person F"),
            ContactFiles.Person("pg", "Person G"), ContactFiles.Person("ph", "Person H"), ContactFiles.Person("pi", "Person I"));
        f.Load();
        f.ForgetWrites();
        choices = new MentionChoices(f.Contacts, log.CreateLogger());
        choices.Open();
    }

    private void UseTemplates(params string[] templates) =>
        f.Repository.Update(f.Clone, () => f.Seed(TemplatesFile, ContactFiles.Templates(templates)));

    private static string[] Names(IEnumerable<Contact> contacts) => [.. contacts.Select(contact => contact.FullName)];

    // Find

    [Fact]
    public void Lists_at_most_seven_contacts_in_the_order_of_Contacts_search()
    {
        Assert.Equal(
            ["Ana Pop", "Person A", "Person B", "Person C", "Person D", "Person E", "Person F"],
            Names(choices.Find("")));
        Assert.Equal(7, MentionChoices.MostShown);
    }

    [Fact]
    public void Lists_the_first_seven_of_a_search_that_finds_more()
    {
        Assert.Equal(
            ["Person A", "Person B", "Person C", "Person D", "Person E", "Person F", "Person G"],
            Names(choices.Find("person")));
    }

    [Fact]
    public void Lists_every_contact_a_search_finds_when_there_are_fewer_than_seven()
    {
        Assert.Equal(["Person H"], Names(choices.Find("person h")));
        Assert.Equal(["Ana Pop"], Names(choices.Find("POP")));
    }

    [Fact]
    public void Lists_the_contacts_whose_name_starts_with_the_query_before_other_matches_within_the_seven_choices()
    {
        f.SeedGroup("friends", 2000,
            ContactFiles.Person("r1", "Abe A", ("reportsTo", "aleeming")), ContactFiles.Person("r2", "Abe B", ("reportsTo", "aleeming")),
            ContactFiles.Person("r3", "Abe C", ("reportsTo", "aleeming")), ContactFiles.Person("r4", "Abe D", ("reportsTo", "aleeming")),
            ContactFiles.Person("r5", "Abe E", ("reportsTo", "aleeming")), ContactFiles.Person("r6", "Abe F", ("reportsTo", "aleeming")),
            ContactFiles.Person("r7", "Abe G", ("reportsTo", "aleeming")), ContactFiles.Person("r8", "Abe H", ("reportsTo", "aleeming")),
            ContactFiles.Person("al", "Zed Alias", ("alias", "aleeming")),
            ContactFiles.Person("mn", "Min Lu"));
        f.Load();

        Assert.Equal(
            ["Min Lu", "Zed Alias", "Abe A", "Abe B", "Abe C", "Abe D", "Abe E"],
            Names(choices.Find("min")));
    }

    [Fact]
    public void Lists_no_contact_when_the_search_finds_none()
    {
        Assert.Empty(choices.Find("nobody"));
    }

    [Fact]
    public void Lists_no_contact_when_there_is_no_repository()
    {
        f.Repository.Select(null);

        Assert.Empty(choices.Find(""));
    }

    [Fact]
    public void Rejects_a_null_query()
    {
        Assert.Throws<ArgumentNullException>(() => choices.Find(null!));
    }

    [Fact]
    public void Rejects_null_contacts_or_a_null_logger()
    {
        Assert.Throws<ArgumentNullException>(() => new MentionChoices(null!, log.CreateLogger()));
        Assert.Throws<ArgumentNullException>(() => new MentionChoices(f.Contacts, null!));
    }

    // Templates

    [Fact]
    public void Starts_on_the_first_template_when_opened()
    {
        Assert.Equal("Ana Pop", choices.HeaderOf(Ana));
    }

    [Fact]
    public void Starts_again_on_the_first_template_each_time_it_is_opened()
    {
        choices.NextTemplate();
        choices.NextTemplate();

        choices.Open();

        Assert.Equal("Ana Pop", choices.HeaderOf(Ana));
    }

    [Fact]
    public void Starts_on_the_template_used_last_once_it_is_moved_first()
    {
        choices.NextTemplate();
        choices.NextTemplate();
        choices.MentionOf(Ana);
        Assert.Null(choices.MoveUsedTemplateFirst());

        choices.Open();

        Assert.Equal("Ana", choices.HeaderOf(Ana));
    }

    [Fact]
    public void Cannot_change_the_template_with_one_template()
    {
        UseTemplates(FullName);

        Assert.False(choices.CanChangeTemplate);
    }

    [Fact]
    public void Cannot_change_the_template_with_the_default_list_of_one_template()
    {
        f.Repository.Update(f.Clone, () => f.Disk.DeleteFile(f.PathOf(TemplatesFile)));

        Assert.False(choices.CanChangeTemplate);
    }

    [Fact]
    public void Can_change_the_template_with_two_templates()
    {
        UseTemplates(FullName, FirstName);

        Assert.True(choices.CanChangeTemplate);
    }

    [Fact]
    public void Moves_to_the_next_template_and_back_to_the_first_after_the_last()
    {
        Assert.Equal("Ana Pop", choices.HeaderOf(Ana));
        choices.NextTemplate();
        Assert.Equal("Ana Pop (Engineer)", choices.HeaderOf(Ana));
        choices.NextTemplate();
        Assert.Equal("Ana", choices.HeaderOf(Ana));
        choices.NextTemplate();
        Assert.Equal("Ana Pop", choices.HeaderOf(Ana));
    }

    [Fact]
    public void Stays_on_the_only_template_when_asked_for_the_next()
    {
        UseTemplates(FirstName);
        choices.Open();

        choices.NextTemplate();

        Assert.Equal("Ana", choices.HeaderOf(Ana));
    }

    [Fact]
    public void Shows_a_contact_that_lacks_a_value_the_template_names_by_its_full_name_in_the_header()
    {
        choices.NextTemplate();

        Assert.Equal("Bob Stan", choices.HeaderOf(new Contact("bob", "Bob Stan")));
    }

    [Fact]
    public void Shows_the_header_as_the_templates_Markdown_with_each_value_escaped()
    {
        UseTemplates("{fullName} (_{alias}_)");
        choices.Open();

        Assert.Equal("Ana \\*QA\\* (_ana\\_pop_)", choices.HeaderOf(new Contact("ana", "Ana *QA*", Alias: "ana_pop")));
    }

    [Fact]
    public void Gives_the_whole_mention_link_in_the_current_template()
    {
        Assert.Equal("[Ana Pop](contact:ana \"{fullName}\")", choices.MentionOf(Ana));
        choices.NextTemplate();
        Assert.Equal("[Ana Pop (Engineer)](contact:ana \"{fullName} ({title})\")", choices.MentionOf(Ana));
        choices.NextTemplate();
        Assert.Equal("[Ana](contact:ana \"{firstName}\")", choices.MentionOf(Ana));
    }

    // MoveUsedTemplateFirst

    [Fact]
    public void Moves_the_template_of_the_last_mention_first_keeping_the_others_in_order_and_gives_nothing_to_show()
    {
        choices.NextTemplate();
        choices.NextTemplate();
        choices.MentionOf(Ana);

        var failure = choices.MoveUsedTemplateFirst();

        Assert.Null(failure);
        Assert.Equal([FirstName, FullName, WithTitle], f.TemplatesInFile());
        Assert.Equal([FirstName, FullName, WithTitle], f.Contacts.MentionTemplates);
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Moves_the_template_the_last_mention_used_even_after_the_list_moved_on_to_another_template()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);
        choices.NextTemplate();

        Assert.Null(choices.MoveUsedTemplateFirst());

        Assert.Equal([WithTitle, FullName, FirstName], f.TemplatesInFile());
    }

    [Fact]
    public void Moves_the_template_the_last_mention_used_even_when_the_templates_changed_since()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);
        UseTemplates(FullName, FirstName, WithTitle);

        Assert.Null(choices.MoveUsedTemplateFirst());

        Assert.Equal([WithTitle, FullName, FirstName], f.TemplatesInFile());
    }

    [Fact]
    public void Writes_nothing_when_the_template_used_is_already_first()
    {
        choices.MentionOf(Ana);

        Assert.Null(choices.MoveUsedTemplateFirst());

        f.AssertNothingWritten();
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Gives_the_words_to_show_and_logs_an_Error_when_the_file_cannot_be_read_now()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);
        f.SeedBytes(TemplatesFile, ContactFiles.Utf8("{ not json"));

        var failure = choices.MoveUsedTemplateFirst();

        Assert.StartsWith(MoveFailedWords, failure);
        Assert.False(string.IsNullOrWhiteSpace(failure![MoveFailedWords.Length..]));
        Assert.Single(log.Events.At(LogEventLevel.Error));
        Assert.Equal([FullName, WithTitle, FirstName], f.Contacts.MentionTemplates);
    }

    [Fact]
    public void Gives_the_words_to_show_with_the_write_failure_and_logs_an_Error_when_the_file_cannot_be_written()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);
        var before = f.Bytes(TemplatesFile);
        f.Files.FailWritesAfter(0, new IOException("disk full"));

        var failure = choices.MoveUsedTemplateFirst();

        Assert.Equal(MoveFailedWords + "disk full", failure);
        Assert.Single(log.Events.At(LogEventLevel.Error));
        Assert.Equal(before, f.Bytes(TemplatesFile));
        Assert.Equal([FullName, WithTitle, FirstName], f.Contacts.MentionTemplates);
    }

    [Fact]
    public void Gives_nothing_to_show_and_writes_nothing_when_no_mention_was_made_yet()
    {
        choices.NextTemplate();

        Assert.Null(choices.MoveUsedTemplateFirst());

        f.AssertNothingWritten();
        log.Events.AssertNoProblems();
    }

    [Fact]
    public void Rejects_a_null_contact_for_the_header_and_the_mention()
    {
        Assert.Throws<ArgumentNullException>(() => choices.HeaderOf(null!));
        Assert.Throws<ArgumentNullException>(() => choices.MentionOf(null!));
    }

    [Fact]
    public void Gives_the_words_to_show_and_logs_an_Error_when_there_is_no_repository()
    {
        choices.MentionOf(Ana);
        f.Repository.Select(null);

        var failure = choices.MoveUsedTemplateFirst();

        Assert.StartsWith(MoveFailedWords, failure);
        Assert.Single(log.Events.At(LogEventLevel.Error));
    }

    [Fact]
    public void Gives_the_platforms_words_for_a_saved_move_whose_notice_failed_and_logs_an_Error()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);
        f.Contacts.Changed += (_, _) => throw new IOException("Changed failed.");

        var failure = choices.MoveUsedTemplateFirst();

        Assert.Equal("Saved, but the app couldn't finish updating: Changed failed.", failure);
        Assert.Single(log.Events.At(LogEventLevel.Error));
        Assert.Equal([WithTitle, FullName, FirstName], f.TemplatesInFile());
    }

    [Fact]
    public void Lets_any_other_failure_pass_on_unlogged()
    {
        choices.NextTemplate();
        choices.MentionOf(Ana);

        // Inside a Save change the repository's lock is held, so the move throws InvalidOperationException.
        Assert.Throws<InvalidOperationException>(() => f.Contacts.Save("team", "ana", current =>
        {
            choices.MoveUsedTemplateFirst();
            return current!;
        }));

        log.Events.AssertNoProblems();
    }
}
