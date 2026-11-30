using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>
/// How Task View shows a title's or description's mentions: with the contact's current text, or the stored text when Contacts
/// has none. Which text is a mention is Rendering's, tested there. Search matches the task as saved, not as shown.
/// </summary>
[Unit]
public class LiveMentionsTests
{
    private const string AnaOld = "[Old Name](contact:ana \"{fullName}\")";

    private readonly ListTasks _services = new();

    public LiveMentionsTests() =>
        _services.UseContacts(["{fullName}", "{firstName}"], ContactFiles.Person("ana", "Ana Pop", ("firstName", "Ana")), ContactFiles.Person("bob", "Bob Stan"));

    [Fact]
    public void Search_matches_a_mentions_stored_text_and_not_its_live_text()
    {
        _services.Add($"Call {AnaOld} today");
        var filter = new ListFilter(_services.Contacts);

        filter.SearchText = "Old Name";
        var byStored = filter.Matching(_services.Tasks);
        filter.SearchText = "Ana Pop";
        var byLive = filter.Matching(_services.Tasks);

        Assert.Single(byStored);
        Assert.Empty(byLive);
    }
}
