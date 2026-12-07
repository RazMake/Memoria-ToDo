using System.Windows;
using Memoria.ToDo.Testing;
using System.Windows.Input;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

/// <summary>
/// Ctrl+/ meeting the editors that host the Title and the Description: the Add editor, and the Title editor and Description editor
/// Task View uses to edit one field. Each is built in memory and gets real key events, so the host's Save keys and the field's
/// snippet key meet as they do on screen. When the user sets the Save shortcut to Ctrl+/, Save wins; Ctrl+/ outside the two
/// fields does nothing. The key's other rules are in <see cref="SnippetListKeyTests"/>.
/// </summary>
[Unit]
public class SnippetListSaveKeyTests
{
    private const string Add = "Add editor";
    private const string TitleEditorName = "Title editor";
    private const string DescriptionEditorName = "Description editor";

    private readonly EditorServices _services = new();

    [WpfTheory]
    [InlineData(Add)]
    [InlineData(TitleEditorName)]
    [InlineData(DescriptionEditorName)]
    public void Ctrl_slash_in_a_hosted_field_opens_the_snippet_list_and_does_not_save(string hostName)
    {
        using var host = Open(hostName);

        Assert.True(host.PressInField(ModifierKeys.Control, Key.Oem2));

        Assert.NotEmpty(host.ShownSnippets);
        Assert.Equal(0, host.Saves);
    }

    [WpfTheory]
    [InlineData(Add)]
    [InlineData(TitleEditorName)]
    [InlineData(DescriptionEditorName)]
    public void With_Save_set_to_Ctrl_slash_Ctrl_slash_in_a_hosted_field_saves_and_opens_no_snippet_list(string hostName)
    {
        _services.SaveKeys.Set(ModifierKeys.Control, Key.Oem2);
        using var host = Open(hostName);

        Assert.True(host.PressInField(ModifierKeys.Control, Key.Oem2));

        Assert.Equal(1, host.Saves);
        Assert.Empty(host.ShownSnippets);
    }

    [WpfFact]
    public void Ctrl_slash_in_the_Add_editors_tag_box_opens_no_snippet_list()
    {
        using var host = Open(Add);

        host.PressIn(EditorFields.Field(host.Editor, EditorFields.Tags), ModifierKeys.Control, Key.Oem2);

        Assert.Empty(host.ShownSnippets);
    }

    private HostedEditor Open(string hostName) => hostName switch
    {
        Add => HostedEditor.Add(_services),
        TitleEditorName => HostedEditor.Title(_services),
        DescriptionEditorName => HostedEditor.Description(_services),
        _ => throw new ArgumentOutOfRangeException(nameof(hostName), hostName, "Not a host these tests build."),
    };

    /// <summary>One editor in an in-memory host, counting the Save requests it raises.</summary>
    private sealed class HostedEditor : IDisposable
    {
        private readonly InMemoryHost _host;
        private readonly string _fieldName;

        private HostedEditor(FrameworkElement editor, string fieldName)
        {
            Editor = editor;
            _fieldName = fieldName;
            _host = new InMemoryHost(editor);
        }

        public FrameworkElement Editor { get; }

        public int Saves { get; private set; }

        public IReadOnlyList<string> ShownSnippets => EditorFields.ShownSnippets(Editor);

        public static HostedEditor Add(EditorServices services)
        {
            var editor = services.CreateEditor();
            var hosted = new HostedEditor(editor, EditorFields.Title);
            editor.SaveRequested += (_, _) => hosted.Saves++;
            return hosted;
        }

        public static HostedEditor Title(EditorServices services)
        {
            services.UseRepository();
            var editor = services.CreateTitleEditor();
            var hosted = new HostedEditor(editor, EditorFields.Title);
            editor.SaveRequested += (_, _) => hosted.Saves++;
            return hosted;
        }

        public static HostedEditor Description(EditorServices services)
        {
            services.UseRepository();
            var editor = services.CreateDescriptionEditor();
            editor.TaskId = services.Tasks.StartDraft().TaskId;
            var hosted = new HostedEditor(editor, EditorFields.Description);
            editor.SaveRequested += (_, _) => hosted.Saves++;
            return hosted;
        }

        /// <summary>Presses the chord in the editor's text field. Returns whether a key took it.</summary>
        public bool PressInField(ModifierKeys modifiers, Key key) => PressIn(EditorFields.Field(Editor, _fieldName), modifiers, key);

        public bool PressIn(UIElement element, ModifierKeys modifiers, Key key) => InMemoryHost.Press(element, modifiers, key);

        public void Dispose() => _host.Dispose();
    }
}
