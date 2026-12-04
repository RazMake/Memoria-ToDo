using Memoria.ToDo.Shared.Fakes;

namespace Memoria.ToDo.Shared.Contacts.Tests;

/// <summary>
/// Contacts the details tests read, loaded: Me (Razvan Popov, Director), team (Ana Pop with alias anap and employee ID E-17, Engineer, pronouns she, career path se,
/// reporting to razvanp, in Cluj, day start 9:30, level start 2024-03-14; Bob Stan, Designer, reporting to anap), ex-team (Cris Ilie),
/// friends (Dan Rus, Neighbor, with the team field location Oradea), and the pronoun and career path data types.
/// </summary>
internal static class DetailsContacts
{
    public static ContactsFixture Typical()
    {
        var f = new ContactsFixture();
        f.SeedMe(100, ContactFiles.Person("razvanp", "Razvan Popov", ("title", "Director")));
        f.SeedGroup("team", 1000,
            ContactFiles.Person("anap", "Ana Pop", ("employeeId", "E-17"), ("title", "Engineer"), ("pronounsKey", "she"), ("careerPathKey", "se"),
                ("reportsTo", "razvanp"), ("location", "Cluj"), ("dayStartTime", "9:30"), ("levelStartDate", "2024-03-14")),
            ContactFiles.Person("bob", "Bob Stan", ("title", "Designer"), ("reportsTo", "anap")));
        f.SeedGroup("ex-team", 2000, ContactFiles.Person("cris", "Cris Ilie"));
        f.SeedGroup("friends", 3000, ContactFiles.Person("dan", "Dan Rus", ("title", "Neighbor"), ("location", "Oradea")));
        f.SeedDataTypes();
        f.Load();
        return f;
    }

    /// <summary>The details of the contact in the group, as the apps build them.</summary>
    public static ContactDetails DetailsOf(this ContactsFixture f, string group, string alias) =>
        ContactDetails.Of(f.Contacts, f.Group(group), f.Member(group, alias));
}
