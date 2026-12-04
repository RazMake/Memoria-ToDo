using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// While the editor's screen runs (<see cref="EditorFields.WatchContacts"/> until <see cref="EditorFields.UnwatchContacts"/>), a change in
/// Contacts raises <see cref="EditorFields.ContactsChanged"/> so the activity redraws the chips. The notice may come on any thread; the
/// activity moves it to the UI thread. Add and Edit share this through <see cref="EditorFields"/>, so Add's tests stand for both.
/// </summary>
[Unit]
public sealed class AddEditor_watching_contacts : AddEditorMentionTestBase
{
    private const string Old = "[Old Name](contact:anap \"{fullName}\")";

    public AddEditor_watching_contacts() => UseContacts();

    [Fact]
    public void tells_the_screen_when_a_contact_changes_while_it_runs()
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;
        Editor.WatchContacts();

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal(1, notices);
    }

    [Fact]
    public void shows_the_contact_s_new_text_on_the_chip_once_told()
    {
        SetDescription("call " + Old, 0);
        Editor.WatchContacts();
        string? seenWhenTold = null;
        Editor.ContactsChanged += (_, _) => seenWhenTold = Assert.Single(Editor.MentionChipsOf(EditorField.Description)).Text;

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal("Ana Rus", seenWhenTold);
        Assert.Equal("Ana Rus", Assert.Single(Editor.MentionChipsOf(EditorField.Description)).Text);
    }

    [Fact]
    public void leaves_the_fields_text_and_selections_alone_when_a_contact_changes()
    {
        Editor.Edit(EditorField.Title, new TextAndSelection("Ask " + Old, 2, 1));
        SetDescription("call " + Old + " now", 3, 4);
        Editor.FocusedField = EditorField.Description;
        var title = Editor.Title;
        var description = Editor.Description;
        var place = Editor.Place;
        Editor.WatchContacts();

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal((title, description, place), (Editor.Title, Editor.Description, Editor.Place));
    }

    [Fact]
    public async Task tells_the_screen_when_the_change_comes_on_another_thread()
    {
        var told = new TaskCompletionSource();
        Editor.ContactsChanged += (_, _) => told.TrySetResult();
        Editor.WatchContacts();

        await Task.Run(() => Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus")), TestContext.Current.CancellationToken);

        await told.Task.WaitAsync(TestWait.ForSignal, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void tells_the_screen_nothing_before_it_runs()
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal(0, notices);
    }

    [Fact]
    public void tells_the_screen_nothing_once_it_stops()
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;
        Editor.WatchContacts();
        Editor.UnwatchContacts();

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal(0, notices);
    }

    [Fact]
    public void holds_one_handler_on_Contacts_while_the_screen_runs_even_when_it_starts_twice()
    {
        var (contacts, counting) = ContactsWithSubscriberCount.Over(Services.Contacts);
        var editor = new AddEditor(Services.Tasks, contacts, Services.TagColors, Services.Time, Services.Log.CreateLogger());

        editor.WatchContacts();
        editor.WatchContacts();

        Assert.Equal(1, counting.ChangedHandlers);
    }

    [Fact]
    public void holds_no_handler_on_Contacts_once_the_screen_stops()
    {
        var (contacts, counting) = ContactsWithSubscriberCount.Over(Services.Contacts);
        var editor = new AddEditor(Services.Tasks, contacts, Services.TagColors, Services.Time, Services.Log.CreateLogger());
        editor.WatchContacts();

        editor.UnwatchContacts();

        Assert.Equal(0, counting.ChangedHandlers);
    }

    [Fact]
    public void stopping_a_screen_that_never_ran_does_nothing()
    {
        var (contacts, counting) = ContactsWithSubscriberCount.Over(Services.Contacts);
        var editor = new AddEditor(Services.Tasks, contacts, Services.TagColors, Services.Time, Services.Log.CreateLogger());

        editor.UnwatchContacts();

        Assert.Equal(0, counting.ChangedHandlers);
    }

    [Fact]
    public void tells_the_screen_again_of_a_change_when_it_runs_again_after_stopping()
    {
        var notices = 0;
        Editor.WatchContacts();
        Editor.UnwatchContacts();
        Editor.WatchContacts();
        Editor.ContactsChanged += (_, _) => notices++;

        Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Assert.Equal(1, notices);
    }

    [Fact]
    public void tells_the_screen_nothing_the_first_time_it_runs()
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;

        Editor.WatchContacts();

        Assert.Equal(0, notices);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void tells_the_screen_once_when_it_runs_again_so_a_contact_renamed_while_it_was_stopped_is_redrawn(bool contactChangedWhileStopped)
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;
        Editor.WatchContacts();
        Editor.UnwatchContacts();
        if (contactChangedWhileStopped) Services.ChangeContacts(ContactFiles.Person("anap", "Ana Rus"));

        Editor.WatchContacts();

        Assert.Equal(1, notices);
    }

    [Fact]
    public void tells_the_screen_nothing_when_it_starts_again_while_it_already_runs()
    {
        var notices = 0;
        Editor.ContactsChanged += (_, _) => notices++;
        Editor.WatchContacts();

        Editor.WatchContacts();

        Assert.Equal(0, notices);
    }
}
