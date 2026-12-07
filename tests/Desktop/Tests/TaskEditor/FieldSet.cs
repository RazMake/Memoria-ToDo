using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// The Title field and the Description field as Add builds them, over one set of picker lists, with no window: typing, keys, undo, and
/// losing the focus are driven on the real editors, so the events come in the order AvalonEdit raises them. Shared test setup.
/// </summary>
internal sealed class FieldSet : IDisposable
{
    private readonly List<string> _reports = [];
    private readonly InMemoryHost _host;

    /// <summary>Builds the fields over the services, giving them a repository, so tasks can be added and referenced.</summary>
    public FieldSet(EditorServices services)
    {
        services.UseRepository();
        Services = services;
        Lists = new PickerLists(services.Tasks, services.Contacts, Palette.Colors, services.Theme, Serilog.Core.Logger.None);
        var taskId = services.Tasks.StartDraft().TaskId;
        var images = new ImageInsertion(services.Tasks, services.Clipboard, services.ImageFiles, services.Files, () => taskId, _reports.Add, Serilog.Core.Logger.None);
        var snippets = new SnippetInserter(services.Time, services.Clipboard, Lists.TaskReferences.Open, images.InsertClipboardOrChosen);
        var router = new KeyRouter();
        var title = new TitleField(services.Theme, Lists, snippets, router, services.Pointer, services.Mode, _reports.Add, Serilog.Core.Logger.None);
        var description = new DescriptionField(services.Theme, Lists, snippets, images, router, services.Pointer, services.Mode, _reports.Add, Serilog.Core.Logger.None);
        // The fields' key routing is the production one. An editor's host is what makes the router see held modifier keys.
        var host = new StackPanel { Children = { title.Editor, description.Editor } };
        router.Listen(host, new KeyMap());
        _host = new InMemoryHost(host);
        Title = new TestField(title.Editor);
        Description = new TestField(description.Editor);
    }

    public void Dispose() => _host.Dispose();

    public EditorServices Services { get; }

    public PickerLists Lists { get; }

    public TestField Title { get; }

    public TestField Description { get; }

    /// <summary>The snippet list's items, in order: empty while it is closed.</summary>
    public IReadOnlyList<string> ShownSnippets => Lists.SnippetChoices.Items;

    /// <summary>Whether the snippet list is open.</summary>
    public bool SnippetListIsOpen => Lists.SnippetChoices.IsOpen;

    /// <summary>One text field of the set, driven as the user drives it.</summary>
    internal sealed class TestField
    {
        public TestField(StyledTextEditor editor) => Editor = editor;

        public StyledTextEditor Editor { get; }

        public string Text => Editor.Text;

        /// <summary>Puts the text in the field with the selection, as a user's earlier work, which Undo doesn't undo.</summary>
        public TestField Set(string text, int start = 0, int length = 0)
        {
            Editor.Text = text;
            Editor.Select(start, length);
            Editor.Document.UndoStack.ClearAll();
            return this;
        }

        /// <summary>Puts the cursor at the offset with nothing selected, as a click does.</summary>
        public void Cursor(int offset) => Editor.Select(offset, 0);

        /// <summary>Types the text one character at a time at the cursor, over the selection, as the keyboard does.</summary>
        public void Type(string text)
        {
            foreach (var character in text)
            {
                Editor.TextArea.PerformTextInput(character.ToString());
            }
        }

        /// <summary>Presses Backspace, as the key does.</summary>
        public void Backspace() => EditingCommands.Backspace.Execute(null, Editor.TextArea);

        public void Undo() => Editor.Undo();

        /// <summary>The field loses the keyboard focus, as when the user clicks elsewhere.</summary>
        public void LoseFocus() =>
            Editor.TextArea.RaiseEvent(new KeyboardFocusChangedEventArgs(Keyboard.PrimaryDevice, Environment.TickCount, Editor.TextArea, null)
            {
                RoutedEvent = Keyboard.LostKeyboardFocusEvent,
            });

        /// <summary>Presses the chord as key events on the field, which the editor's own routing handles. Returns whether a key took it.</summary>
        public bool Press(ModifierKeys modifiers, Key key) => InMemoryHost.Press(Editor, modifiers, key);

        /// <summary>Presses Ctrl and the key of the "/" position, which opens the snippet list.</summary>
        public bool CtrlSlash() => Press(ModifierKeys.Control, Key.OemQuestion);

        /// <summary>Where the selection starts and how long it is; length 0 is the cursor.</summary>
        public (int Start, int Length) Selection => (Editor.SelectionStart, Editor.SelectionLength);
    }
}
