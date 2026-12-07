// TEMPORARY diagnostic probe; delete before finishing.
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Memoria.ToDo.Desktop.TaskEditor.Tests;

internal static class DiagnosticProbe
{
    public static void Write(DependencyObject root, string listId)
    {
        var list = EditorFields.Field(root, listId);
        list.UpdateLayout();
        var report = new StringBuilder();
        report.AppendLine($"Screen {SystemParameters.PrimaryScreenWidth}x{SystemParameters.PrimaryScreenHeight} work {SystemParameters.WorkArea}");
        report.AppendLine($"List actual {list.ActualWidth}x{list.ActualHeight}");
        foreach (var viewer in Memoria.ToDo.Desktop.VisualTree.Visuals(list).OfType<ScrollViewer>())
        {
            report.AppendLine($"Viewer vis={viewer.VerticalScrollBarVisibility} computed={viewer.ComputedVerticalScrollBarVisibility} extent={viewer.ExtentHeight} viewport={viewer.ViewportHeight} actual={viewer.ActualHeight} max={viewer.MaxHeight} style={viewer.Style?.TargetType} template={viewer.Template?.GetHashCode()}");
        }

        foreach (var bar in Memoria.ToDo.Desktop.VisualTree.Visuals(list).OfType<ScrollBar>())
        {
            report.AppendLine($"Bar {bar.Orientation} vis={bar.Visibility} isVisible={bar.IsVisible} enabled={bar.IsEnabled} actual={bar.ActualWidth}x{bar.ActualHeight} templateNull={bar.Template is null}");
        }

        foreach (var block in Memoria.ToDo.Desktop.VisualTree.Visuals(list).OfType<TextBlock>())
        {
            var text = Memoria.ToDo.Desktop.Fakes.OpenWindows.TextOf(block);
            var codes = string.Join(" ", text.Select(c => ((int)c).ToString("X4")));
            var chain = new List<string>();
            for (DependencyObject? parent = VisualTreeHelper.GetParent(block); parent is not null && parent != list; parent = VisualTreeHelper.GetParent(parent))
            {
                chain.Add(parent.GetType().Name);
            }

            report.AppendLine($"Block visible={block.IsVisible} vis={block.Visibility} h={block.ActualHeight} font={block.FontFamily} size={block.FontSize} text='{text}' codes=[{codes}] chain={string.Join("<", chain.Take(6))}");
        }

        foreach (var item in Memoria.ToDo.Desktop.VisualTree.Visuals(list).OfType<ListBoxItem>().Take(2))
        {
            report.AppendLine($"Item h={item.ActualHeight} min={item.MinHeight} margin={item.Margin} padding={item.Padding}");
        }

        foreach (var button in Memoria.ToDo.Desktop.VisualTree.Visuals(list).OfType<Button>().Take(2))
        {
            report.AppendLine($"Button h={button.ActualHeight} min={button.MinHeight} margin={button.Margin} padding={button.Padding} font={button.FontFamily} size={button.FontSize}");
        }

        var dpi = VisualTreeHelper.GetDpi(list);
        var window = Window.GetWindow(root);
        var frame = EditorFields.FrameOnScreen(root, listId);
        var (left, lineBottom) = EditorFields.PlaceOnScreen(root, EditorFields.Description, 5);
        report.AppendLine($"Window left={window?.Left} top={window?.Top} actualH={window?.ActualHeight} lineBottomDip={lineBottom / dpi.DpiScaleY} frameTopDip={frame.Top / dpi.DpiScaleY} frameHeightDip={frame.Height / dpi.DpiScaleY} frameBottomDip={frame.Bottom / dpi.DpiScaleY}");
        report.AppendLine($"Dpi {dpi.DpiScaleX} fonts: {string.Join(", ", Fonts.SystemFontFamilies.Select(f => f.Source).Where(s => s.StartsWith("Segoe", StringComparison.Ordinal)).Order())}");

        File.WriteAllText(Path.Combine(Path.GetTempPath(), "memoria-probe.txt"), report.ToString());
    }
}
