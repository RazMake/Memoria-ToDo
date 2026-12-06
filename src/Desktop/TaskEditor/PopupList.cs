using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// A <see cref="ChoiceList"/> shown as one button per item, one under another, drawn on the surface of the popup it sits in, in the
/// theme's text color and row highlight. It scrolls when its rows are taller than the height all the snippets fit in, and keeps the
/// item Down moved to in view. It never takes the keyboard focus, so the field keeps it while the list is open. A click chooses an item.
/// </summary>
internal class PopupList : ListBox
{
    private static readonly DependencyProperty TopProperty =
        DependencyProperty.Register(nameof(Top), typeof(UIElement), typeof(PopupList));

    private const string TextBrush = "TextFillColorPrimaryBrush";

    // Tall enough for all eleven snippets at once, which is the longest list that isn't scrolled: each row takes about 50 in the
    // Fluent theme, whose list item container adds its own minimum height and margin to the button's.
    private const double ShownHeight = 600;

    /// <param name="row">How an item is drawn, as <see cref="Row"/> begins; a row may draw more than the item's text.</param>
    public PopupList(string automationId, ChoiceList list, FrameworkElementFactory row)
    {
        Focusable = false;
        BorderThickness = new Thickness(0);
        ScrollViewer.SetHorizontalScrollBarVisibility(this, ScrollBarVisibility.Disabled);
        AutomationProperties.SetAutomationId(this, automationId);
        Template = RowsInScroller();
        ClickableItems.AttachByPosition(this, row, list.Choose);
        ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(StackPanel)));
        this.ShowChoices(list);
    }

    /// <summary>What shows above the rows, outside the scrolling; none by default, which takes no room.</summary>
    protected UIElement? Top
    {
        get => (UIElement?)GetValue(TopProperty);
        set => SetValue(TopProperty, value);
    }

    /// <summary>A row: a button, named and showing its item's text, that reads in the theme's text color. It never takes the focus, since a field that loses it closes the list.</summary>
    public static FrameworkElementFactory Row()
    {
        var row = ClickableItems.ItemButton();
        row.SetValue(FocusableProperty, false);
        row.SetValue(HorizontalContentAlignmentProperty, HorizontalAlignment.Left);
        row.SetResourceReference(ForegroundProperty, TextBrush);
        row.SetBinding(AutomationProperties.NameProperty, new Binding("."));
        return row;
    }

    // No surface of its own: the popup's frame is the surface. The top content, when there is some, sits above the scrolled rows.
    private static ControlTemplate RowsInScroller()
    {
        var top = new FrameworkElementFactory(typeof(ContentPresenter));
        top.SetValue(DockPanel.DockProperty, Dock.Top);
        top.SetValue(ContentPresenter.ContentProperty, new TemplateBindingExtension(TopProperty));
        var scroller = new FrameworkElementFactory(typeof(ScrollViewer));
        scroller.SetValue(FocusableProperty, false);
        scroller.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled);
        scroller.SetValue(MaxHeightProperty, ShownHeight);
        scroller.AppendChild(new FrameworkElementFactory(typeof(ItemsPresenter)));
        var layout = new FrameworkElementFactory(typeof(DockPanel));
        layout.AppendChild(top);
        layout.AppendChild(scroller);
        return new ControlTemplate(typeof(PopupList)) { VisualTree = layout };
    }
}
