using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using Memoria.ToDo.Desktop.Platform;
using Memoria.ToDo.Shared.Contacts;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Desktop.TaskEditor;

/// <summary>
/// The contacts as a <see cref="PopupList"/> whose rows read "<b>Full Name</b> (<i>alias</i>)", taken from the
/// <see cref="ContactPicking"/> that shows the list. The alias is in the theme's italic color, which follows a switch between light and dark.
/// </summary>
internal sealed class MentionRowList
{
    private static readonly DependencyProperty AliasBrushProperty =
        DependencyProperty.RegisterAttached("AliasBrush", typeof(Brush), typeof(MentionRowList));

    private readonly ITheme _theme;
    private readonly RowLook _look = new();

    // The rows read the alias's color from the look, so one assignment recolors every row.
    private MentionRowList(Func<ContactPicking?> shower, ITheme theme)
    {
        _theme = theme;
        Row = PopupList.Row();
        Row.SetBinding(ContentControl.ContentProperty, new Binding
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ListBoxItem), 1),
            Path = new PropertyPath(ItemsControl.AlternationIndexProperty),
            Converter = new RowAt(shower, _look),
        });
    }

    /// <summary>How a contact row is drawn.</summary>
    private FrameworkElementFactory Row { get; }

    /// <summary>A list of the contacts, which has no top content.</summary>
    public static PopupList Create(ChoiceList list, Func<ContactPicking?> shower, ITheme theme)
    {
        var (row, follow) = Of(shower, theme);
        return follow(new PopupList("MentionList", list, row));
    }

    /// <summary>The factory of <paramref name="shower"/>'s contact rows, for a <see cref="PopupList"/> that <see cref="Follow"/>s the theme.</summary>
    public static (FrameworkElementFactory Row, Func<PopupList, PopupList> Follow) Of(Func<ContactPicking?> shower, ITheme theme)
    {
        var rows = new MentionRowList(shower, theme);
        return (rows.Row, rows.Follow);
    }

    // A row's alternation index is its position, which finds its contact.
    private PopupList Follow(PopupList rows)
    {
        rows.AlternationCount = MentionChoices.MostShown;
        void ShowTheme() => _look.SetValue(AliasBrushProperty, TagLook.Paint(TextLooks.Of(_theme.IsDark).Italic));
        _ = new ThemeFollower(rows, _theme, ShowTheme);
        ShowTheme();
        return rows;
    }

    private sealed class RowLook : DependencyObject;

    private sealed class RowAt(Func<ContactPicking?> shower, DependencyObject look) : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var text = new TextBlock();
            if (shower()?.Rows is { } rows && value is int position && position < rows.Count)
            {
                text.Inlines.Add(new Run(rows[position].FullName) { FontWeight = FontWeights.Bold });
                text.Inlines.Add(new Run(" ("));
                var alias = new Run(rows[position].Alias) { FontStyle = FontStyles.Italic };
                alias.SetBinding(TextElement.ForegroundProperty, new Binding { Source = look, Path = new PropertyPath(AliasBrushProperty) });
                text.Inlines.Add(alias);
                text.Inlines.Add(new Run(")"));
            }

            return text;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
