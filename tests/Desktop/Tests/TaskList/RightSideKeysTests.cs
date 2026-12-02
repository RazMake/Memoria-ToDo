using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>
/// Which row key a key pressed on the right side acts as: anywhere inside the right side, such as on the formatted description a
/// click gives the focus to, or on the Markdown source shown when the web view fails, except in the tag control and an open
/// description edit, and only while a task is selected.
/// </summary>
[Unit]
public class RightSideKeysTests
{
    // Built on first use, inside the test, since WPF elements need the test's STA thread.
    private Tree? _tree;

    private Tree T => _tree ??= new Tree();

    private StackPanel _details => T.Details;
    private StackPanel _description => T.Description;
    private TextBox _source => T.Source;
    private StackPanel _tagControl => T.TagControl;
    private TextBox _tagField => T.TagField;
    private TextBox _editor => T.Editor;
    private TextBox _outside => T.Outside;

    private sealed class Tree
    {
        public StackPanel Details { get; } = new();
        public StackPanel Description { get; } = new();
        public TextBox Source { get; } = new();
        public StackPanel TagControl { get; } = new();
        public TextBox TagField { get; } = new();
        public TextBox Editor { get; } = new();
        public TextBox Outside { get; } = new();

        public Tree()
        {
            Description.Children.Add(Source);
            TagControl.Children.Add(TagField);
            Details.Children.Add(Description);
            Details.Children.Add(TagControl);
            Details.Children.Add(Editor);
        }
    }
    private RowAction? Act(object? source, ModifierKeys modifiers, Key key, bool editing = false, bool selected = true) =>
        RightSideKeys.ActionFor(source, _details, _tagControl, editing, selected, modifiers, key);

    [WpfTheory]
    [InlineData(ModifierKeys.None, Key.F2, "Edit")]
    [InlineData(ModifierKeys.Shift, Key.F2, "EditTitle")]
    [InlineData(ModifierKeys.None, Key.Delete, "Delete")]
    [InlineData(ModifierKeys.Control, Key.D, "Resolve")]
    [InlineData(ModifierKeys.Alt, Key.Up, "MoveUp")]
    [InlineData(ModifierKeys.Alt, Key.Down, "MoveDown")]
    [InlineData(ModifierKeys.None, Key.Enter, "Toggle")]
    public void A_row_key_on_the_pane_itself_acts_on_the_selected_task(ModifierKeys modifiers, Key key, string expected)
    {
        Assert.Equal(expected, Act(_details, modifiers, key)?.ToString());
    }

    [WpfTheory]
    [InlineData(ModifierKeys.None, Key.F2, "Edit")]
    [InlineData(ModifierKeys.Shift, Key.F2, "EditTitle")]
    [InlineData(ModifierKeys.None, Key.Delete, "Delete")]
    [InlineData(ModifierKeys.Control, Key.D, "Resolve")]
    [InlineData(ModifierKeys.Alt, Key.Up, "MoveUp")]
    [InlineData(ModifierKeys.Alt, Key.Down, "MoveDown")]
    public void A_row_key_on_the_formatted_description_inside_the_pane_acts_on_the_selected_task(ModifierKeys modifiers, Key key, string expected)
    {
        Assert.Equal(expected, Act(_description, modifiers, key)?.ToString());
    }

    [WpfTheory]
    [InlineData(Key.Up)]
    [InlineData(Key.Down)]
    [InlineData(Key.PageDown)]
    public void Up_and_Down_and_the_other_scrolling_keys_stay_with_the_pane(Key key)
    {
        Assert.Null(Act(_description, ModifierKeys.None, key));
        Assert.Null(Act(_details, ModifierKeys.None, key));
    }

    [WpfFact]
    public void Keys_in_the_tag_control_keep_their_own_meaning()
    {
        Assert.Null(Act(_tagField, ModifierKeys.None, Key.Delete));
        Assert.Null(Act(_tagControl, ModifierKeys.None, Key.F2));
        Assert.Null(Act(_tagField, ModifierKeys.None, Key.Enter));
    }

    [WpfTheory]
    [InlineData(ModifierKeys.None, Key.F2)]
    [InlineData(ModifierKeys.None, Key.Delete)]
    [InlineData(ModifierKeys.Control, Key.D)]
    [InlineData(ModifierKeys.None, Key.Enter)]
    public void Keys_in_an_open_description_edit_keep_their_own_meaning_wherever_the_focus_is_on_the_pane(ModifierKeys modifiers, Key key)
    {
        Assert.Null(Act(_editor, modifiers, key, editing: true));
        Assert.Null(Act(_details, modifiers, key, editing: true));
    }

    [WpfFact]
    public void The_Markdown_source_shown_when_the_web_view_failed_acts_on_the_selected_task_for_row_keys()
    {
        Assert.Equal(RowAction.Edit, Act(_source, ModifierKeys.None, Key.F2));
        Assert.Equal(RowAction.Delete, Act(_source, ModifierKeys.None, Key.Delete));
    }

    [WpfTheory]
    [InlineData(ModifierKeys.None, Key.Left)]
    [InlineData(ModifierKeys.None, Key.Right)]
    [InlineData(ModifierKeys.None, Key.Up)]
    [InlineData(ModifierKeys.Shift, Key.Right)]
    [InlineData(ModifierKeys.Control, Key.C)]
    [InlineData(ModifierKeys.Control, Key.A)]
    public void The_Markdown_source_keeps_the_keys_that_select_and_copy_text(ModifierKeys modifiers, Key key)
    {
        Assert.Null(Act(_source, modifiers, key));
    }

    [WpfFact]
    public void Nothing_acts_with_no_task_selected()
    {
        Assert.Null(Act(_details, ModifierKeys.None, Key.F2, selected: false));
        Assert.Null(Act(_description, ModifierKeys.None, Key.Delete, selected: false));
        Assert.Null(Act(_source, ModifierKeys.Control, Key.D, selected: false));
    }

    [WpfFact]
    public void A_key_outside_the_pane_is_not_routed_here()
    {
        Assert.Null(Act(_outside, ModifierKeys.None, Key.F2));
        Assert.Null(Act(null, ModifierKeys.None, Key.F2));
    }

    [WpfFact]
    public void Works_with_no_tag_control_showing()
    {
        Assert.Equal(RowAction.Edit, RightSideKeys.ActionFor(_description, _details, null, false, true, ModifierKeys.None, Key.F2));
    }
}
