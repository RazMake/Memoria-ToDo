using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Memoria.ToDo.Desktop.Platform;
using static Memoria.ToDo.Desktop.VisualTree;

namespace Memoria.ToDo.Desktop.TaskList.Tests;

/// <summary>How a Task View test reads and moves the split between the two sides.</summary>
internal sealed partial class TaskListScreen
{
    private SplitPanes Panes => Visuals(Window).OfType<SplitPanes>().Single();

    /// <summary>The right side's width as a share of the two sides' widths, as the screen shows them now.</summary>
    public double RightSideShare
    {
        get
        {
            Refresh();
            var left = ((FrameworkElement)Panes.Children[0]).ActualWidth;
            var right = ((FrameworkElement)Panes.Children[2]).ActualWidth;
            return right / (left + right);
        }
    }

    /// <summary>The right side's width in pixels.</summary>
    public double RightSideWidth
    {
        get
        {
            Refresh();
            return ((FrameworkElement)Panes.Children[2]).ActualWidth;
        }
    }

    /// <summary>The user drags the bar between the sides by <paramref name="delta"/> pixels, to the right when positive: start, move, release.</summary>
    public void DragSplit(double delta)
    {
        Refresh();
        var bar = Panes.Children.OfType<GridSplitter>().Single();
        bar.RaiseEvent(new DragStartedEventArgs(0, 0) { RoutedEvent = Thumb.DragStartedEvent });
        bar.RaiseEvent(new DragDeltaEventArgs(delta, 0) { RoutedEvent = Thumb.DragDeltaEvent });
        bar.RaiseEvent(new DragCompletedEventArgs(delta, 0, canceled: false) { RoutedEvent = Thumb.DragCompletedEvent });
        Refresh();
    }
}
