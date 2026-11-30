using Memoria.ToDo.Shared.Editing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests.Add;

/// <summary>
/// What the "@" list and chip tests of Add share: the real Contacts seeded with nine people, the mention templates, and the mentions'
/// Markdown as literals. Types as the keyboard does, through <see cref="AddEditorTypingTestBase"/>.
/// </summary>
public abstract class AddEditorMentionTestBase : AddEditorTypingTestBase
{
    protected const string FullName = "{fullName}";
    protected const string FirstName = "{firstName}";
    protected const string WithTitle = "{fullName} ({title})";

    /// <summary>Ana's mention in the full-name template, as it is stored in a field.</summary>
    protected const string AnaMention = "[Ana Pop](contact:ana \"{fullName}\")";

    private protected void UseContacts(params string[] templates) =>
        Services.UseContacts(templates.Length == 0 ? [FullName, FirstName, WithTitle] : templates,
            ContactFiles.Person("ana", "Ana Pop", ("alias", "anap"), ("firstName", "Ana"), ("title", "Engineer")),
            ContactFiles.Person("bob", "Bob Stan", ("firstName", "Bob")),
            ContactFiles.Person("cris", "Cris Ilie", ("alias", "ci")),
            ContactFiles.Person("dan", "Dan Rus"),
            ContactFiles.Person("eva", "Eva Mic"),
            ContactFiles.Person("fay", "Fay Nan"),
            ContactFiles.Person("gus", "Gus Oro"),
            ContactFiles.Person("hal", "Hal Pax"),
            ContactFiles.Person("ira", "Ira Qui"));

    private protected IEnumerable<string> RowTexts => Editor.MentionRows?.Select(row => row.Text) ?? [];

    private protected IReadOnlyList<string> TemplatesInFile =>
        ContactFiles.TemplatesIn(Services.Files.ReadFile(Services.TemplatesPath));

    /// <summary>The user erased the character before the cursor of the Description, as the keyboard's delete key does.</summary>
    private protected void Erase()
    {
        var before = Editor.Description;
        var cursor = before.SelectionStart;
        Editor.Edit(EditorField.Description, new TextAndSelection(before.Text.Remove(cursor - 1, 1), cursor - 1, 0));
    }

    /// <summary>The Description holds this text with the cursor where it says, set by one change from an empty field.</summary>
    private protected void SetDescription(string text, int cursor, int selectionLength = 0) =>
        Editor.Edit(EditorField.Description, new TextAndSelection(text, cursor, selectionLength));
}
