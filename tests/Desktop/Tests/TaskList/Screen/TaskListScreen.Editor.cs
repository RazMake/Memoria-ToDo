using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Memoria.ToDo.Desktop.Fakes;
using System.Windows.Media;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Rendering;
using Memoria.ToDo.Desktop.TaskEditor.Tests;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>How a Task View test reads where the editor's parts sit on the right side during an edit: Save and the Description.</summary>
internal sealed partial class TaskListScreen
{
    /// <summary>The Description editor's Save button, which sits on the right side.</summary>
    public ButtonBase SaveButton => FindButton("Save", Details) ?? throw new InvalidOperationException("The right side shows no \"Save\" button.");

    /// <summary>The editor's Description field.</summary>
    public FrameworkElement EditedDescription => EditedField("Description");

    /// <summary>
    /// The user presses the keys after clicking the selected task's formatted description. The real web view hands such keys to
    /// the window with the web view's own element as their source, not the right side's pane, and WPF's focus may sit elsewhere,
    /// so this sends them from the web view's element. The web view's own hand-off is checked by the web view adapter's tests.
    /// </summary>
    public void PressOnDescription(params Key[] keys)
    {
        Refresh();
        SimulatedKey.Chord(Web.Element, keys);
        if (windows.Visible().Any())
        {
            Refresh();
        }
    }

    /// <summary>Whether the edited Description's cursor sits after its last character.</summary>
    public bool EditedDescriptionCursorIsAtEnd => EditedField("Description") switch
    {
        TextEditor editor => editor.CaretOffset == editor.Text.Length,
        TextBox box => box.CaretIndex == box.Text.Length,
        var other => throw new InvalidOperationException($"{other.GetType().Name} isn't a text field."),
    };

    /// <summary>Puts the edited Description's cursor after its last character and gives it the keyboard focus.</summary>
    public void PutCursorAtEndOfDescription()
    {
        var editor = (TextEditor)EditedField("Description");
        editor.CaretOffset = editor.Text.Length;
        editor.TextArea.Focus();
        Keyboard.Focus(editor.TextArea);
    }

    /// <summary>
    /// Whether the line holding the edited Description's cursor shows on the right side: inside the Description's own view and
    /// inside the right side's visible area, whichever of them scrolled.
    /// </summary>
    public bool EditedDescriptionCursorLineShows
    {
        get
        {
            Refresh();
            var editor = (TextEditor)EditedField("Description");
            var view = editor.TextArea.TextView;
            view.EnsureVisualLines();
            var position = editor.TextArea.Caret.Position;
            var top = view.GetVisualPosition(position, VisualYPosition.LineTop).Y - view.VerticalOffset;
            var bottom = view.GetVisualPosition(position, VisualYPosition.LineBottom).Y - view.VerticalOffset;
            var topInDetails = view.TranslatePoint(new Point(0, top), Details).Y;
            var bottomInDetails = view.TranslatePoint(new Point(0, bottom), Details).Y;
            return top >= -0.5 && bottom <= view.ActualHeight + 0.5
                && topInDetails >= -0.5 && bottomInDetails <= Details.ActualHeight + 0.5;
        }
    }
}
