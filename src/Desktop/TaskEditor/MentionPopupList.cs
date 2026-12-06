using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Memoria.ToDo.Desktop.FormattedView;
using Memoria.ToDo.Desktop.Platform;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// The "@" list's content: above the contact rows (<see cref="MentionRowList"/>), a header that is the contact in the current template as a
/// <see cref="MentionChip"/> and moves to the next template when clicked, and a hint line in the theme's tertiary text color. Both
/// come from the <see cref="ContactPicking"/> that shows the list; one with none shows none. Nothing in it takes the keyboard focus.
/// The header follows a switch between light and dark.
/// </summary>
internal sealed class MentionPopupList : PopupList
{
    private const string TextBrush = "TextFillColorPrimaryBrush";
    private const string HelpBrush = "TextFillColorTertiaryBrush";

    public MentionPopupList(ChoiceList list, Func<ContactPicking?> shower, Func<bool> headerClicked, ITheme theme)
        : this(list, shower, headerClicked, theme, MentionRowList.Of(shower, theme))
    {
    }

    private MentionPopupList(ChoiceList list, Func<ContactPicking?> shower, Func<bool> headerClicked, ITheme theme,
        (FrameworkElementFactory Row, Func<PopupList, PopupList> Follow) rows)
        : base("MentionList", list, rows.Row)
    {
        rows.Follow(this);

        // A click on the chip moves to the next template. The host never takes the focus, since a field that loses it closes the list.
        var header = new ContentControl
        {
            Focusable = false,
            Background = Brushes.Transparent,
            HorizontalAlignment = HorizontalAlignment.Left,
            Margin = new Thickness(0, 0, 0, 4),
            Visibility = Visibility.Collapsed,
        };
        header.SetResourceReference(Control.ForegroundProperty, TextBrush);
        AutomationProperties.SetAutomationId(header, "MentionHeader");
        header.MouseLeftButtonUp += (_, e) =>
        {
            headerClicked();
            e.Handled = true;
        };

        var hint = new TextBlock { Margin = new Thickness(5, 0, 0, 4), Visibility = Visibility.Collapsed };
        AutomationProperties.SetAutomationId(hint, "MentionHint");
        hint.SetResourceReference(TextBlock.ForegroundProperty, HelpBrush);

        // A chip doesn't follow the theme, so a theme switch makes a new one.
        void Show()
        {
            var text = shower()?.Header ?? "";
            header.Content = text == "" ? null : new MentionChip(text, theme.IsDark);
            header.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
            hint.Text = shower()?.TemplateHint ?? "";
            hint.Visibility = hint.Text == "" ? Visibility.Collapsed : Visibility.Visible;
        }

        Top = new StackPanel { Children = { header, hint } };
        _ = new ThemeFollower(this, theme, Show);
        list.Changed += Show;
    }
}
