using Memoria.ToDo.Shared.Contacts;
using IContacts = Memoria.ToDo.Shared.Contacts.IContacts;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// What an Add test builds on: a real Tasks module and a real Contacts over fake files, with the fake tag colors and the log the code
/// under test writes to. Shared test setup, not a fake of a port.
/// </summary>
internal sealed class AddServices : TasksOverFakeFiles
{
    public AddServices() : base("android-add-tests")
    {
        Time.UseLocalTimeZone(TimeZoneInfo.Utc);
        Contacts = TestContactStore.Create(Files).Contacts;
    }

    public FakeTagColors TagColors { get; } = new();

    /// <summary>The real Contacts over the fake files, which the editors list and show mentions from. Empty and with no repository until <see cref="UseContacts"/>.</summary>
    public IContacts Contacts { get; }

    /// <summary>
    /// Seeds a "team" group with the members, and the mention templates when given (else Contacts' default list), then gives Contacts
    /// its repository folder. A member is <c>ContactFiles.Person(...)</c>.
    /// </summary>
    public void UseContacts(string[]? templates, params string[] members) => Contacts.UseContacts(Files, Clone, templates, members);

    /// <summary>Rewrites the "team" group with the members and has Contacts read it again, as a sync does.</summary>
    public void ChangeContacts(params string[] members) => Contacts.ChangeContacts(Files, Clone, members);

    /// <summary>The file Contacts keeps its mention templates in.</summary>
    public string TemplatesPath => TestContactStore.PathOf(Clone, TestContactStore.TemplatesFile);

    /// <summary>A new Add editor over these services, as the next Add screen is.</summary>
    internal AddEditor NewAddEditor() => new(Tasks, Contacts, TagColors, Time, Log.CreateLogger());

    /// <summary>A new Edit editor over these services.</summary>
    internal EditEditor NewEditEditor() => new(Tasks, Contacts, TagColors, Time, Log.CreateLogger());

    /// <summary>The entries the code under test logged.</summary>
    public InMemoryLogSink Log { get; } = new();

    /// <summary>Makes tags t1 … t6 used 6, 5, 4, 3, 2, and 1 times, so t1 … t5 are the five most used. Needs <see cref="TasksOverFakeFiles.UseRepository"/> first.</summary>
    public void UseSixTags()
    {
        for (var i = 1; i <= 6; i++)
        {
            UseTag($"t{i}", 7 - i);
        }
    }
}
