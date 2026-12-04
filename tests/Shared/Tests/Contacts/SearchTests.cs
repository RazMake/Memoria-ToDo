using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>Search: every typed word must appear, ignoring case, in some known field.</summary>
[Unit]
public sealed class SearchTests
{
    private readonly ContactsFixture f = new();

    private List<string> Found(string text) => ContactsFixture.Aliases(f.Contacts.Search(text));

    private void Seed(params string[] members)
    {
        f.SeedGroup("team", 1000, members);
        f.Load();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t \n")]
    public void Matches_everyone_for_empty_or_blank_text(string text)
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana"));
        f.SeedGroup("friends", 2000, ContactFiles.Person("2", "Bo"));
        f.SeedMe(100, ContactFiles.Person("3", "Me"));
        f.Load();

        Assert.Equal(["1", "2", "3"], Found(text));
    }

    [Fact]
    public void Rejects_missing_text()
    {
        Seed(ContactFiles.Person("1", "Ana"));

        Assert.Throws<ArgumentNullException>(() => f.Contacts.Search(null!));
    }

    [Fact]
    public void Matches_a_word_inside_a_field_ignoring_case()
    {
        Seed(ContactFiles.Person("1", "Ana Popa"), ContactFiles.Person("2", "Bo Li"));

        Assert.Equal(["1"], Found("POP"));
        Assert.Equal(["2"], Found("bo li"));
    }

    [Fact]
    public void Needs_every_word_to_match()
    {
        Seed(ContactFiles.Person("1", "Ana Popa", ("title", "Lead")), ContactFiles.Person("2", "Ana Li", ("title", "Dev")));

        Assert.Equal(["1"], Found("ana lead"));
        Assert.Empty(Found("ana ghost"));
    }

    [Fact]
    public void Lets_the_words_match_in_different_fields()
    {
        Seed(ContactFiles.Person("1", "Ana", ("title", "Lead"), ("location", "Oslo")), ContactFiles.Person("2", "Bo", ("title", "Lead"), ("location", "Rome")));

        Assert.Equal(["1"], Found("lead oslo"));
        Assert.Equal(["2"], Found("rome lead"));
    }

    [Theory]
    [InlineData("employeeId", "zippy")]
    [InlineData("firstName", "Zippy")]
    [InlineData("title", "Zippy")]
    [InlineData("location", "Zippy")]
    [InlineData("levelId", "zippy")]
    [InlineData("workingType", "Zippy")]
    [InlineData("pronounsKey", "zippy")]
    [InlineData("careerPathKey", "zippy")]
    [InlineData("reportsTo", "zippy")]
    public void Searches_every_known_text_field(string field, string value)
    {
        Seed(ContactFiles.Person("1", "Ana", (field, value)), ContactFiles.Person("2", "Bo"));

        Assert.Equal(["1"], Found("zippy"));
    }

    [Fact]
    public void Searches_the_alias()
    {
        Seed(ContactFiles.Person("zippy", "Ana"), ContactFiles.Person("bo", "Bo"));

        Assert.Equal(["zippy"], Found("zippy"));
    }

    [Fact]
    public void Matches_a_word_found_anywhere_in_the_nickname_ignoring_case()
    {
        Seed(ContactFiles.Person("1", "Ana", ("nickname", "Big Zippy Boss")), ContactFiles.Person("2", "Bo"));

        Assert.Equal(["1"], Found("ZIPPY"));
        Assert.Equal(["1"], Found("ppy bo"));
    }

    [Fact]
    public void Lets_the_words_match_across_the_nickname_and_other_fields()
    {
        Seed(ContactFiles.Person("1", "Ana", ("nickname", "Zippy"), ("location", "Oslo")), ContactFiles.Person("2", "Bo", ("nickname", "Zippy"), ("location", "Rome")));

        Assert.Equal(["1"], Found("zippy oslo"));
    }

    [Fact]
    public void Still_finds_a_contact_without_a_nickname_by_its_first_name()
    {
        Seed(ContactFiles.Person("1", "Ana Popa", ("firstName", "Zippy")), ContactFiles.Person("2", "Bo"));

        Assert.Equal(["1"], Found("zippy"));
    }

    [Fact]
    public void Searches_the_alias_and_the_full_name()
    {
        Seed(ContactFiles.Person("77123", "Ana"), ContactFiles.Person("2", "Zoe"));

        Assert.Equal(["77123"], Found("7712"));
        Assert.Equal(["2"], Found("zoe"));
    }

    [Fact]
    public void Searches_a_time_as_hours_and_minutes_with_two_digits_even_when_the_file_holds_one()
    {
        Seed(ContactFiles.Person("1", "Ana", ("dayStartTime", "9:30")), ContactFiles.Person("2", "Bo", ("dayStartTime", "10:15")));

        Assert.Equal(["1"], Found("09:30"));
        Assert.Equal(["2"], Found("10:15"));
    }

    [Fact]
    public void Searches_a_time_written_with_two_digits_in_the_file()
    {
        Seed(ContactFiles.Person("1", "Ana", ("dayStartTime", "09:30")));

        Assert.Equal(["1"], Found("09:30"));
    }

    [Fact]
    public void Searches_each_date_as_year_month_day()
    {
        Seed(
            ContactFiles.Person("1", "Ana", ("levelStartDate", "2025-03-01")),
            ContactFiles.Person("2", "Bo", ("teamMemberSince", "2019-07-15")),
            ContactFiles.Person("3", "Cy", ("exitDate", "2024-12-31")));

        Assert.Equal(["1"], Found("2025-03-01"));
        Assert.Equal(["2"], Found("2019-07-15"));
        Assert.Equal(["3"], Found("2024-12-31"));
    }

    [Fact]
    public void Searches_the_other_team_fields_in_a_group_that_is_not_a_team()
    {
        f.SeedGroup("friends", 2000, ContactFiles.Person("1", "Ana", ("location", "Oslo"), ("levelId", "l62"), ("workingType", "Remote")));
        f.Load();

        Assert.Equal(["1"], Found("oslo"));
        Assert.Equal(["1"], Found("l62"));
        Assert.Equal(["1"], Found("remote"));
    }

    [Fact]
    public void Does_not_search_the_group_name()
    {
        f.SeedGroup("friends", 2000, ContactFiles.Person("1", "Ana"));
        f.Load();

        Assert.Empty(Found("friends"));
    }

    [Fact]
    public void Does_not_search_unknown_fields()
    {
        Seed("""{ "alias": "1", "fullName": "Ana", "nick": "Zippy", "notes": [ "zippy" ] }""");

        Assert.Empty(Found("zippy"));
    }

    [Fact]
    public void Sorts_matches_by_full_name_then_alias_ignoring_case()
    {
        Seed(
            ContactFiles.Person("5", "bob"),
            ContactFiles.Person("4", "Bob"),
            ContactFiles.Person("2", "Cy"),
            ContactFiles.Person("3", "Ann"),
            ContactFiles.Person("1", "ann"));

        Assert.Equal(["1", "3", "4", "5", "2"], Found(""));
    }

    // Ranking: a word that starts a name, then one inside a name, then one only in another field.

    [Fact]
    public void Lists_name_starts_first_then_a_word_inside_the_alias_then_matches_in_other_fields()
    {
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("reportsTo", "aleeming")),
            ContactFiles.Person("2", "Beth Ray", ("reportsTo", "aleeming")),
            ContactFiles.Person("aleeming", "Aaron Zed"),
            ContactFiles.Person("4", "Zoe Minh"),
            ContactFiles.Person("5", "Min Lu"),
            ContactFiles.Person("6", "Cy Nobody"));

        Assert.Equal(["5", "4", "aleeming", "1", "2"], Found("min"));
    }

    [Theory]
    [InlineData("MIN", "Zed", "firstName", "Minnie")]
    [InlineData("min", "Zed", "nickname", "Minty Fresh")]
    [InlineData("min", "Zed", "alias", "min7")]
    [InlineData("min", "Zed Minor", "title", "")]
    [InlineData("min", "Minor Zed", "title", "")]
    public void Ranks_a_word_that_starts_the_first_name_nickname_alias_or_a_full_name_word_before_the_rest(string typed, string fullName, string field, string value)
    {
        var alias = field == "alias" ? value : "9";
        (string, string)[] fields = field == "alias" ? [] : [(field, value)];
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("employeeId", "xmin")),
            ContactFiles.Person("2", "Ben Ray", ("location", "min")),
            ContactFiles.Person(alias, fullName, fields));

        Assert.Equal([alias, "1", "2"], Found(typed));
    }

    [Theory]
    [InlineData("firstName", "xminnie")]
    [InlineData("nickname", "big minty")]
    [InlineData("alias", "aleeming")]
    public void Ranks_a_word_found_elsewhere_in_the_first_name_nickname_or_alias_before_one_found_only_in_another_field(string field, string value)
    {
        var alias = field == "alias" ? value : "9";
        (string, string)[] fields = field == "alias" ? [] : [(field, value)];
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("location", "min")),
            ContactFiles.Person(alias, "Zed Ray", fields));

        Assert.Equal([alias, "1"], Found("min"));
    }

    [Fact]
    public void Ranks_a_word_found_only_in_the_employee_ID_with_the_other_fields()
    {
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("location", "min")),
            ContactFiles.Person("2", "Zed Ray", ("employeeId", "xmin7")),
            ContactFiles.Person("3", "Min Lu"));

        Assert.Equal(["3", "1", "2"], Found("min"));
    }

    [Fact]
    public void Ranks_a_word_inside_a_full_name_word_before_one_found_only_in_another_field()
    {
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("location", "min")),
            ContactFiles.Person("2", "Zed Admin"));

        Assert.Equal(["2", "1"], Found("min"));
    }

    [Fact]
    public void Gives_a_contact_the_worst_rank_among_the_typed_words()
    {
        Seed(
            ContactFiles.Person("aleeming", "Amy"),
            ContactFiles.Person("2", "Min Lu", ("reportsTo", "aleeming")),
            ContactFiles.Person("alex", "Zed Minh"));

        Assert.Equal(["alex", "aleeming", "2"], Found("min ale"));
    }

    [Fact]
    public void Sorts_matches_of_one_rank_by_full_name_then_alias_ignoring_case()
    {
        Seed(
            ContactFiles.Person("5", "min lu"),
            ContactFiles.Person("4", "Min Lu"),
            ContactFiles.Person("3", "Zed Min"),
            ContactFiles.Person("1", "ann min"),
            ContactFiles.Person("2", "Cy Zed", ("location", "min")),
            ContactFiles.Person("6", "Abe Zed", ("location", "min")));

        Assert.Equal(["1", "4", "5", "3", "6", "2"], Found("min"));
    }

    [Fact]
    public void Finds_the_same_contacts_whatever_their_rank_and_leaves_out_the_rest()
    {
        Seed(
            ContactFiles.Person("1", "Abe Fox", ("reportsTo", "aleeming")),
            ContactFiles.Person("2", "Zoe Minh"),
            ContactFiles.Person("aleeming", "Aaron Zed"),
            ContactFiles.Person("4", "Cy Nobody"));

        Assert.Equal(["1", "2", "aleeming"], Found("min").Order().ToList());
    }

    [Fact]
    public void Searches_contacts_of_every_group()
    {
        f.SeedGroup("team", 1000, ContactFiles.Person("1", "Ana", ("title", "Lead")));
        f.SeedGroup("friends", 2000, ContactFiles.Person("2", "Bo", ("title", "Lead")));
        f.Load();

        Assert.Equal(["1", "2"], Found("lead"));
    }
}
