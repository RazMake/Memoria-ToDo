using Memoria.ToDo.Shared.Editing;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Edit;

/// <summary>Edit has the same "@" list and chips as Add, since both are <see cref="EditorFields"/>. These check the wiring Edit adds around them.</summary>
[Unit]
public sealed class EditEditor_mentions
{
    private const string AnaMention = "[Ana Pop](contact:ana \"{fullName}\")";

    private readonly AddServices _services = new();
    private readonly EditEditor _editor;

    public EditEditor_mentions()
    {
        _services.UseRepository();
        _services.UseContacts(["{fullName}", "{firstName}"],
            ContactFiles.Person("ana", "Ana Pop", ("alias", "anap"), ("firstName", "Ana")),
            ContactFiles.Person("bob", "Bob Stan"));
        var task = _services.Tasks.Add(_services.Tasks.StartDraft() with { Title = "Call", Description = "see " });
        _editor = _services.NewEditEditor();
        _editor.Open(new(task, new(task.Id, task.Title, task.Description, task.Tags)));
        _editor.FocusedField = EditorField.Description;
    }

    private void TypeAtEnd(string typed)
    {
        foreach (var key in typed)
        {
            var before = _editor.Description;
            _editor.Edit(EditorField.Description, new TextAndSelection(before.Text + key, before.Text.Length + 1, 0));
        }
    }

    [Fact]
    public void typing_an_at_sign_lists_contacts_and_a_choice_inserts_the_mention_that_saving_keeps()
    {
        TypeAtEnd("@ana");
        Assert.Equal(["Ana Pop (anap)"], _editor.MentionRows?.Select(row => row.Text));

        _editor.ChooseMention(0);
        Assert.Equal($"see {AnaMention}", _editor.Description.Text);
        Assert.True(_editor.Save());

        Assert.Equal($"see {AnaMention}", _services.Tasks.All.Single().Description);
    }

    [Fact]
    public void tells_the_screen_when_a_contact_changes_while_it_runs_and_not_after_it_stops()
    {
        var notices = 0;
        _editor.ContactsChanged += (_, _) => notices++;
        _editor.WatchContacts();

        _services.ChangeContacts(ContactFiles.Person("ana", "Ana Rus"));
        _editor.UnwatchContacts();
        _services.ChangeContacts(ContactFiles.Person("ana", "Ana Pop"));

        Assert.Equal(1, notices);
    }

    [Fact]
    public void a_deletion_that_touches_a_mention_removes_it_whole()
    {
        TypeAtEnd("@ana");
        _editor.ChooseMention(0);
        var text = _editor.Description.Text;

        _editor.Edit(EditorField.Description, new TextAndSelection(text[..^1], text.Length - 1, 0));

        Assert.Equal(new TextAndSelection("see ", 4, 0), _editor.Description);
    }
}
