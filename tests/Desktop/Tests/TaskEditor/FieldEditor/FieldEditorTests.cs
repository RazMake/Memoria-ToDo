using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ICSharpCode.AvalonEdit;
using Memoria.ToDo.Desktop.Fakes;
using Memoria.ToDo.Shared.Fakes;
using Memoria.ToDo.Shared.Tasks;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests.FieldEditor;

/// <summary>
/// The Title editor and the Description editor the Task list uses to edit one field in place, as a window that hosts them shows
/// them. Each test follows one path. Their keys, styling, and snippets come from the same part as Add's fields, whose rules the
/// Add window's tests check. Save results, change reports, and image widths are in the unit tests.
/// </summary>
[UX("FieldEditor")]
[Collection(ScreenTests.Collection)]
public class FieldEditorTests
{
    private static readonly Regex ImageLink = new(@"!\[([^\]]*)\]\(([^)]+)\)", RegexOptions.None, TimeSpan.FromSeconds(5));
    private static readonly string LongText = string.Join("\n\n", Enumerable.Range(1, 200).Select(i => $"line {i}"));

    [WpfFact]
    public void The_Description_editor_shows_its_value_and_its_keys_and_Save_button_ask_to_save_or_cancel()
    {
        using var host = FieldEditorHost.OpenDescription("Two litres");
        host.UseTheme(dark: false);
        host.Editor.TaskId = "task-7";
        Assert.Equal("Two litres", host.Editor.Value);
        Assert.Equal("Two litres", host.Text);
        Assert.Equal("task-7", host.Editor.TaskId);

        var save = host.SaveButton;
        Assert.Same(host.Editor.FindResource("AccentButtonStyle"), save.Style);
        Assert.False(save.IsDefault);
        var tip = save.ToolTip is ToolTip { Content: var content } ? content?.ToString() : save.ToolTip?.ToString();
        Assert.Contains("Ctrl+Enter", tip);

        host.Edit("Two litres!");
        Assert.True(host.Editor.HasChanges);
        host.Edit("Two litres");
        Assert.False(host.Editor.HasChanges);

        host.Press(Key.LeftCtrl, Key.Enter);
        Assert.Equal((1, 0), (host.Saves, host.Cancels));

        host.Services.SaveKeys.Set(ModifierKeys.Control, Key.S);
        host.Press(Key.LeftCtrl, Key.Enter);
        Assert.Equal(1, host.Saves);
        host.Press(Key.LeftCtrl, Key.S);
        Assert.Equal(2, host.Saves);

        host.Press(Key.Enter);
        Assert.Equal((2, 0), (host.Saves, host.Cancels));
        Assert.True(host.FieldHasFocus);
        var text = host.Text;
        host.Press(Key.LeftCtrl, Key.LeftShift, Key.Enter);
        Assert.Equal((2, 0), (host.Saves, host.Cancels));
        Assert.Equal(text, host.Text);

        host.Press(Key.Escape);
        Assert.Equal((2, 1), (host.Saves, host.Cancels));

        OpenWindows.Click(host.SaveButton);
        Assert.Equal((3, 1), (host.Saves, host.Cancels));

        host.Layout();
        host.Focus();
        ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        Assert.Same(host.SaveButton, Keyboard.FocusedElement);
        host.Press(Key.LeftCtrl, Key.Enter);
        Assert.Equal((4, 1), (host.Saves, host.Cancels));
        host.Press(Key.Escape);
        Assert.Equal((4, 2), (host.Saves, host.Cancels));

        host.Layout();
        host.Focus();
        OpenWindows.UseTheKeyboard();
        ((UIElement)Keyboard.FocusedElement).MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        host.Layout();
        Assert.True(OpenWindows.DrawsFocusOutline(host.SaveButton), "No outline frames Save.");
    }

    [WpfFact]
    public void Ctrl_slash_in_the_Description_editor_opens_the_snippet_list_styles_the_text_and_keeps_pasted_images()
    {
        using var host = FieldEditorHost.OpenDescription("a b c");
        host.Edit("a b c", 2, 1);
        host.Press(Key.LeftCtrl, Key.B);
        Assert.Equal("a **b** c", host.Text);

        host.Edit("Plan", 0);
        host.Press(Key.LeftCtrl, Key.D2);
        Assert.Equal("## Plan", host.Text);

        host.Edit("a ", 2);
        host.Type("/");
        Assert.Empty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal("a /", host.Text);

        host.Edit("", 0);
        host.Press(Key.LeftCtrl, Key.OemQuestion);
        Assert.NotEmpty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal("", host.Text);
        host.Press(Key.Escape);
        Assert.Empty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal(0, host.Cancels);
        host.Press(Key.Escape);
        Assert.Equal(1, host.Cancels);

        host.Edit("ab", 1);
        host.Services.Clipboard.Image = FakeImageEncoder.Image(ImageFormat.Png, 100, 80);
        host.Press(Key.LeftCtrl, Key.V);
        var link = Assert.Single(ImageLink.Matches(host.Text));
        Assert.Equal("a" + link.Value + "b", host.Text);
        Assert.Contains(host.Editor.TaskId, link.Groups[2].Value);
        Assert.True(host.Services.Files.FileExists(host.Services.DraftImagePath(link.Groups[2].Value)));

        host.Edit("![a](images/a.png) ![b](images/b.png)");
        host.Editor.SetImageWidth(1, 200);
        Assert.Equal("![a](images/a.png) ![b|200](images/b.png)", host.Text);
        Assert.True(EditorFields.Undo(host.Editor, EditorFields.Description));
        Assert.Equal("![a](images/a.png) ![b](images/b.png)", host.Text);

        host.Edit("first line\nsecond line");
        host.Editor.FocusEnd();
        Assert.True(host.FieldHasFocus);
        Assert.Equal((host.Text.Length, 0), host.Selection);

        host.Edit("ab", 1);
        host.Services.Clipboard.ImageFailure = new System.Runtime.InteropServices.ExternalException("The clipboard is busy.");
        host.Press(Key.LeftCtrl, Key.V);
        Assert.True(host.ShowsText("image"));
        Assert.Equal("ab", host.Text);
    }

    [WpfFact]
    public void The_Description_editor_fills_the_height_it_is_given_and_shows_a_failed_save_above_Save()
    {
        using var host = FieldEditorHost.OpenDescription(height: 900);
        var description = EditorFields.Field(host.Editor, EditorFields.Description);
        var (filled, _) = host.PlaceOf(description);
        var (save, _) = host.PlaceOf(host.SaveButton);
        Assert.True(filled.Height > 400, $"The Description is only {filled.Height} tall.");
        Assert.True(save.Top - filled.Bottom < 60, "The Description stops far above Save.");

        host.Editor.Value = LongText;
        var (scrolling, editorHeight) = host.PlaceOf(description);
        Assert.Equal(filled.Height, scrolling.Height, 0.5);
        Assert.True(host.PlaceOf(host.SaveButton).Place.Bottom <= editorHeight, "Save is pushed out of the editor.");

        host.Editor.Value = "Oat milk";
        var before = host.PlaceOf(description).Place.Height;
        Assert.False(host.Editor.Save(_ => throw new IOException("The disk is full.")));
        Assert.True(host.ShowsText("The disk is full."));
        var (shorter, height) = host.PlaceOf(description);
        var (below, _) = host.PlaceOf(host.SaveButton);
        var message = host.PlaceOf(host.TextBlockShowing(host.Texts.Single(text => text.Contains("disk is full", StringComparison.OrdinalIgnoreCase)))).Place;
        Assert.True(shorter.Height < before, "The Description did not give way to the message line.");
        Assert.True(below.Bottom <= height, "Save is pushed out of the editor.");
        Assert.True(below.Top >= shorter.Bottom, "Save is not below the Description.");
        Assert.True(below.Top >= message.Bottom, "Save is not below the message line.");
        Assert.True(height - below.Bottom < 40, "Save is not at the bottom.");
        Assert.True(host.Editor.ActualWidth - below.Right < 40, "Save is not at the right.");
        Assert.True(below.Left > host.Editor.ActualWidth / 2, "Save is not on the right half.");

        Assert.True(host.Editor.Save(_ => { }));
        Assert.False(host.ShowsText("The disk is full."));
        Assert.False(host.Editor.Save(_ => throw new TaskNotFoundException()));
        Assert.True(host.ShowsText("no longer exists"));
    }

    [WpfFact]
    public void The_cursor_stays_in_view_after_Enter_a_list_Enter_a_command_a_heading_and_a_key_after_the_wheel_in_both_editors()
    {
        var longLine = string.Join(" ", Enumerable.Repeat("wrapping", 60));

        using var description = FieldEditorHost.OpenDescription(height: 300);
        var field = (TextEditor)EditorFields.Field(description.Editor, EditorFields.Description);

        description.Edit(LongText + "\n" + longLine);
        PutCursorAtTheEndInView(description, field);
        description.Press(Key.Enter);
        Assert.EndsWith("\n", description.Text);
        Assert.True(CursorLineIsInView(description, field), "Enter at the end of a long line left the cursor out of view.");

        description.Edit(LongText + "\n- " + longLine);
        PutCursorAtTheEndInView(description, field);
        description.Press(Key.Enter);
        Assert.EndsWith("\n- ", description.Text);
        Assert.True(CursorLineIsInView(description, field), "Enter that continues a list left the cursor out of view.");

        description.Edit(LongText + "\n" + longLine);
        PutCursorAtTheEndInView(description, field);
        var before = description.Text;
        description.Press(Key.LeftCtrl, Key.LeftShift, Key.G);
        Assert.NotEqual(before, description.Text);
        Assert.True(CursorLineIsInView(description, field), "A command that adds lines left the cursor out of view.");

        // The heading's larger font is applied when the editor restyles, after the cursor was first brought into view.
        description.Edit(LongText + "\n" + longLine);
        PutCursorAtTheEndInView(description, field);
        description.Press(Key.LeftCtrl, Key.D1);
        Assert.EndsWith("\n# " + longLine, description.Text);
        Assert.True(CursorLineIsInView(description, field), "A heading on a long wrapped last paragraph left the cursor out of view.");

        description.Edit(LongText + "\n" + longLine);
        PutCursorAtTheEndInView(description, field);
        var cursor = description.Selection;
        field.ScrollToVerticalOffset(0);
        Settle(description);
        Assert.Equal(0, field.VerticalOffset);
        Assert.Equal(cursor, description.Selection);
        Assert.False(CursorLineIsInView(description, field), "The scroll should have moved the view away from the cursor.");
        description.Type("x");
        Assert.True(CursorLineIsInView(description, field), "The key after the scroll didn't bring the cursor back.");

        using var title = FieldEditorHost.OpenTitle();
        var titleField = (TextEditor)EditorFields.Field(title.Editor, EditorFields.Title);
        title.Edit(string.Join(" ", Enumerable.Repeat("a very long title", 30)));
        titleField.Select(title.Text.Length, 0);
        titleField.ScrollToHorizontalOffset(0);
        Settle(title);
        title.Press(Key.LeftCtrl, Key.B);
        Assert.Contains("**", title.Text);
        Assert.True(CursorIsInViewSideways(title, titleField), "A command at the end of a long title left the cursor out of view.");
    }

    // Selects the end of the field's text and scrolls the field to its bottom, as a user who typed there sees it.
    private static void PutCursorAtTheEndInView<T>(FieldEditorHost<T> host, TextEditor field)
        where T : FrameworkElement
    {
        host.Focus();
        field.Select(field.Document.TextLength, 0);
        field.ScrollToEnd();
        Settle(host);
        Assert.True(CursorLineIsInView(host, field), "The test could not start with the cursor in view.");
    }

    // Flushes the dispatcher at ContextIdle, below the Background priority the editor restyles at, so a finished restyle's font
    // and wrapping changes are laid out before the caller measures.
    private static void Settle<T>(FieldEditorHost<T> host)
        where T : FrameworkElement
    {
        host.Layout();
        host.Editor.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        host.Layout();
    }

    // Whether the whole line of the cursor, the wrapped row it is on, lies inside the field's visible text area.
    private static bool CursorLineIsInView<T>(FieldEditorHost<T> host, TextEditor field)
        where T : FrameworkElement
    {
        Settle(host);
        var view = field.TextArea.TextView;
        var position = field.TextArea.Caret.Position;
        var top = view.GetVisualPosition(position, ICSharpCode.AvalonEdit.Rendering.VisualYPosition.LineTop).Y - view.ScrollOffset.Y;
        var bottom = view.GetVisualPosition(position, ICSharpCode.AvalonEdit.Rendering.VisualYPosition.LineBottom).Y - view.ScrollOffset.Y;
        return top >= -0.5 && bottom <= view.ActualHeight + 0.5;
    }

    private static bool CursorIsInViewSideways<T>(FieldEditorHost<T> host, TextEditor field)
        where T : FrameworkElement
    {
        Settle(host);
        var view = field.TextArea.TextView;
        var left = view.GetVisualPosition(field.TextArea.Caret.Position, ICSharpCode.AvalonEdit.Rendering.VisualYPosition.TextTop).X - view.ScrollOffset.X;
        return left >= -0.5 && left <= view.ActualWidth + 0.5;
    }

    [WpfFact]
    public void The_Title_editor_keeps_the_title_on_one_line_and_its_keys_ask_to_save_or_cancel()
    {
        using var host = FieldEditorHost.OpenTitle("Buy milk");
        Assert.Equal("Buy milk", host.Editor.Value);
        Assert.Equal("Buy milk", host.Text);
        host.Edit("Buy oat milk");
        Assert.Equal("Buy oat milk", host.Editor.Value);
        Assert.True(host.Editor.HasChanges);
        host.Edit("Buy milk", 8);

        host.Press(Key.Enter);
        Assert.Equal((1, 0), (host.Saves, host.Cancels));
        Assert.Equal("Buy milk", host.Text);

        host.Press(Key.LeftCtrl, Key.Enter);
        Assert.Equal((2, 0), (host.Saves, host.Cancels));

        host.Services.SaveKeys.Set(ModifierKeys.Control, Key.S);
        host.Press(Key.LeftCtrl, Key.Enter);
        Assert.Equal(2, host.Saves);
        host.Press(Key.LeftCtrl, Key.S);
        Assert.Equal(3, host.Saves);

        host.Press(Key.LeftCtrl, Key.LeftShift, Key.Enter);
        Assert.Equal((3, 0), (host.Saves, host.Cancels));
        Assert.Equal("Buy milk", host.Text);

        host.Press(Key.Escape);
        Assert.Equal((3, 1), (host.Saves, host.Cancels));

        host.Edit("do urgent now", 3, 6);
        host.Press(Key.LeftCtrl, Key.LeftShift, Key.C);
        Assert.NotEmpty(EditorFields.ShownColors(host.Editor));
        host.Press(Key.Escape);
        Assert.Empty(EditorFields.ShownColors(host.Editor));
        Assert.Equal(1, host.Cancels);
        host.Press(Key.Escape);
        Assert.Equal(2, host.Cancels);

        host.Edit("a b c", 2, 1);
        host.Press(Key.LeftCtrl, Key.B);
        Assert.Equal("a **b** c", host.Text);

        var textArea = ((TextEditor)EditorFields.Field(host.Editor, EditorFields.Title)).TextArea;
        var args = new DataObjectPastingEventArgs(new DataObject(DataFormats.UnicodeText, "first\r\nsecond"), false, DataFormats.UnicodeText)
        {
            RoutedEvent = DataObject.PastingEvent,
        };
        textArea.RaiseEvent(args);
        Assert.Equal("first second", args.DataObject.GetData(DataFormats.UnicodeText));

        host.Edit("Buy milk");
        host.Editor.FocusEnd();
        Assert.True(host.FieldHasFocus);
        Assert.Equal((8, 0), host.Selection);

        // The snippet list opens in the Title too, with the snippets that work there; Enter with nothing chosen saves.
        host.Edit("", 0);
        host.Type("/");
        Assert.Empty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal("/", host.Text);

        host.Edit("", 0);
        host.Press(Key.LeftCtrl, Key.OemQuestion);
        Assert.Equal(["Date stamp", "Date and time stamp", "Link", "Task reference"], EditorFields.ShownSnippets(host.Editor));
        Assert.True(EditorFields.ListIsInAPopup(host.Editor, EditorFields.SnippetList), "The snippet list is inside the editor, not in a popup.");
        var savesBefore = host.Saves;
        host.Press(Key.Enter);
        Assert.Empty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal(savesBefore + 1, host.Saves);
        Assert.Equal("", host.Text);

        host.Edit("", 0);
        host.Press(Key.LeftCtrl, Key.OemQuestion);
        host.Type("code");
        Assert.Empty(EditorFields.ShownSnippets(host.Editor));
        Assert.Equal("code", host.Text);
    }

    [WpfFact]
    public void The_snippet_color_and_task_lists_are_popups_that_stack_their_rows_scroll_follow_the_theme_and_close_with_the_field_focus()
    {
        using var host = FieldEditorHost.OpenDescription(height: 400);
        host.UseTheme(dark: false);
        host.SettleTheme();
        for (var i = 1; i <= 60; i++)
        {
            host.Services.AddTaskTitled($"Task {i}");
        }

        host.Edit("note ", 5);
        host.Press(Key.LeftCtrl, Key.OemQuestion);
        Assert.Equal(11, EditorFields.ShownSnippets(host.Editor).Count);
        Assert.True(EditorFields.ListIsInAPopup(host.Editor, EditorFields.SnippetList), "The snippet list is inside the editor, not in a popup.");
        var (left, lineBottom) = EditorFields.PlaceOnScreen(host.Editor, EditorFields.Description, 5);
        var place = EditorFields.FrameOnScreen(host.Editor, EditorFields.SnippetList);
        Assert.InRange(place.Left, left - 2, left + 2);
        Assert.InRange(place.Top, lineBottom - 2, lineBottom + 4);

        DiagnosticProbe.Write(host.Editor, EditorFields.SnippetList);
        // No header and no help line: the only texts are the item names. The rows stack, and all fit without scrolling.
        Assert.All(EditorFields.TextsInList(host.Editor, EditorFields.SnippetList), text => Assert.Contains(text, EditorFields.ShownSnippets(host.Editor)));
        var rows = EditorFields.RowPlaces(host.Editor, EditorFields.SnippetList);
        Assert.Equal(11, rows.Count);
        for (var i = 1; i < rows.Count; i++)
        {
            Assert.True(rows[i].Top > rows[i - 1].Top, "The rows are not one under another.");
            Assert.Equal(rows[0].Left, rows[i].Left, 0.5);
        }

        Assert.False(EditorFields.ListScrolls(host.Editor, EditorFields.SnippetList), "The snippet list scrolls though every snippet fits.");

        // Its text is readable on its surface, and follows a theme switch while open.
        Assert.True(Luminance(EditorFields.FirstRowTextBrush(host.Editor, EditorFields.SnippetList)) < 0.5, "Light theme text is not dark.");
        host.UseTheme(dark: true);
        host.Layout();
        Assert.True(Luminance(EditorFields.FirstRowTextBrush(host.Editor, EditorFields.SnippetList)) > 0.5, "Dark theme text is not light.");
        Assert.True(Luminance(EditorFields.SurfaceOfList(host.Editor, EditorFields.SnippetList)!) < 0.5, "Dark theme surface is not dark.");
        host.SettleTheme();

        // The task list: long, in a popup, and the moved-to row stays in view.
        host.Edit("note ", 5);
        host.Press(Key.LeftCtrl, Key.LeftShift, Key.R);
        Assert.Equal(60, EditorFields.ShownTaskReferences(host.Editor).Count);
        Assert.True(EditorFields.ListIsInAPopup(host.Editor, EditorFields.TaskReferenceList), "The task list is inside the editor, not in a popup.");
        Assert.True(EditorFields.ListScrolls(host.Editor, EditorFields.TaskReferenceList), "The long task list does not scroll.");
        for (var i = 0; i < 55; i++)
        {
            host.Press(Key.Down);
        }

        var moved = EditorFields.ShownTaskReferences(host.Editor)[54];
        Assert.True(EditorFields.RowIsInView(host.Editor, EditorFields.TaskReferenceList, moved), "The moved-to row is out of view.");

        // The color list, then the focus leaving the field closes whichever list is open.
        host.Edit("do urgent now", 3, 6);
        host.Press(Key.LeftCtrl, Key.LeftShift, Key.C);
        Assert.True(EditorFields.ListIsInAPopup(host.Editor, EditorFields.ColorList), "The color list is inside the editor, not in a popup.");
        Assert.Empty(EditorFields.ShownTaskReferences(host.Editor));
        host.SaveButton.Focus();
        Assert.Empty(EditorFields.ShownColors(host.Editor));
    }

    private static double Luminance(System.Windows.Media.Brush brush)
    {
        var color = ((System.Windows.Media.SolidColorBrush)brush).Color;
        return (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B) / 255;
    }

    [WpfFact]
    public void Saving_the_Title_marks_an_empty_title_and_shows_a_failed_save_under_the_field()
    {
        using var host = FieldEditorHost.OpenTitle("Buy milk");
        host.Edit("Buy oat milk");
        string? saved = null;
        Assert.True(host.Editor.Save(title => saved = title));
        Assert.Equal("Buy oat milk", saved);
        Assert.Empty(host.Texts);

        foreach (var empty in new[] { "", "   " })
        {
            host.Edit(empty);
            Assert.False(host.Editor.Save(_ => throw new InvalidOperationException("Saved an empty title.")));
            Assert.True(host.FieldIsMarked);
            Assert.Equal(empty, host.Text);
        }

        host.Edit("Buy milk");
        Assert.False(host.FieldIsMarked);

        Assert.False(host.Editor.Save(_ => throw new IOException("The disk is full.")));
        Assert.True(host.ShowsText("The disk is full."));
        Assert.Equal("Buy milk", host.Text);
        Assert.Equal("Buy milk", host.Editor.Value);

        Assert.True(host.Editor.Save(_ => { }));
        Assert.False(host.ShowsText("The disk is full."));
        Assert.False(host.Editor.Save(_ => throw new TaskNotFoundException()));
        Assert.True(host.ShowsText("no longer exists"));
    }
}
