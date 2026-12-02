using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace Memoria.ToDo.Desktop.TaskList;

/// <summary>Decides which row key, if any, a key pressed on the right side acts as.</summary>
internal static class RightSideKeys
{
    /// <summary>
    /// The row action for the key when it was pressed anywhere inside <paramref name="details"/>, except inside
    /// <paramref name="tagControl"/> (may be null) or while a description is edited, and a task is selected; otherwise null.
    /// </summary>
    public static RowAction? ActionFor(object? source, DependencyObject details, DependencyObject? tagControl, bool editingDescription, bool taskSelected,
        ModifierKeys modifiers, Key key)
    {
        if (editingDescription || !taskSelected || source is not DependencyObject start
            || !IsInside(start, details) || (tagControl is not null && IsInside(start, tagControl)))
        {
            return null;
        }

        return RowKeys.ActionFor(modifiers, key);
    }

    private static bool IsInside(DependencyObject element, DependencyObject container)
    {
        for (DependencyObject? current = element; current is not null; current = ParentOf(current))
        {
            if (ReferenceEquals(current, container))
            {
                return true;
            }
        }

        return false;
    }

    private static DependencyObject? ParentOf(DependencyObject element) =>
        (element is Visual or Visual3D ? VisualTreeHelper.GetParent(element) : null) ?? LogicalTreeHelper.GetParent(element);
}
