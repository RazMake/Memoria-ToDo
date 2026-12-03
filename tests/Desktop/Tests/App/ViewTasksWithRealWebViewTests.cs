using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Memoria.ToDo.Desktop.FormattedView;
using Memoria.ToDo.Desktop.Platform.Tests;
using Memoria.ToDo.Testing;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Xunit;

namespace Memoria.ToDo.Desktop.App.Tests;

/// <summary>
/// The wiring Task View needs from the app: the real <c>WpfDescriptionWebView</c> in the real Task View window,
/// over fake tasks, files, theme and browser (see <see cref="RealViewTasks"/>). The UX tests of Task View use a fake web
/// view, and the adapter's own tests host it in a plain panel, so neither shows whether the window really starts the
/// browser and keeps it. The browser's computed styles check table borders; native pointer and keyboard input check
/// mention cards. Each test opens and closes its own window.
/// </summary>
[Integration]
[Collection(ScreenTests.Collection)]
public class ViewTasksWithRealWebViewTests
{
    [WpfFact]
    public async Task Shows_a_hand_over_a_mention_opens_its_card_on_a_real_click_and_keeps_it_when_Ctrl_is_pressed_while_cards_open_on_click()
    {
        using var view = new RealViewTasks();
        view.HoverMode.OpensOnHover = false;
        view.Add("Mention", "Ask [Ana](contact:a1 \"{firstName}\") now");
        var core = await view.ShowAsync();
        var window = view.Window;
        var description = VisualTree.Visuals(window).OfType<FormattedDescription>().Single();
        var card = new Border { Width = 120, Height = 40, Background = System.Windows.Media.Brushes.Gray };
        var opened = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        card.Loaded += (_, _) => opened.TrySetResult();

        var timeline = new List<string>();
        void Note(string what) => timeline.Add($"{what} (active {window.IsActive})");
        window.Activated += (_, _) => Note("window activated");
        window.Deactivated += (_, _) => Note("window deactivated");
        window.LocationChanged += (_, _) => Note("window moved");
        window.IsVisibleChanged += (_, e) => Note($"window visible {e.NewValue}");
        window.PreviewMouseDown += (_, e) => Note($"mouse down {e.ChangedButton}");
        window.PreviewMouseUp += (_, e) => Note($"mouse up {e.ChangedButton}");
        window.PreviewMouseWheel += (_, _) => Note("wheel");
        window.PreviewKeyDown += (_, e) => Note($"key down {e.Key} / system key {e.SystemKey}");
        window.PreviewKeyUp += (_, e) => Note($"key up {e.Key} / system key {e.SystemKey}");
        description.MouseLeave += (_, _) => Note("pointer left the description");
        description.Unloaded += (_, _) => Note("description unloaded");
        description.IsVisibleChanged += (_, e) => Note($"description visible {e.NewValue}");
        card.Loaded += (_, _) => Note("card loaded");
        card.Unloaded += (_, _) => Note("card unloaded");
        description.MentionCard = _ => card;
        var handShown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cursor = DependencyPropertyDescriptor.FromProperty(FrameworkElement.CursorProperty, typeof(FrameworkElement));
        EventHandler cursorChanged = (_, _) =>
        {
            if (description.Cursor == Cursors.Hand)
            {
                handShown.TrySetResult();
            }
        };
        cursor.AddValueChanged(description, cursorChanged);
        try
        {
            var web = view.WebViews.Single();
            var control = (WebView2CompositionControl)web.Element;
            view.Expand("Mention");
            await view.WaitForPageText(core, "Ana");
            Assert.True(await HeightSettled(control, core), "The control never took the page's height.");
            var box = System.Text.Json.JsonSerializer.Deserialize<double[]>(await core.ExecuteScriptAsync(
                "(() => { const r = document.querySelector('[data-mention=\"0\"]').getBoundingClientRect(); return [r.left, r.top, r.width, r.height]; })()"))!;
            var target = new Point(box[0] + (box[2] / 2), box[1] + (box[3] / 2));
            var pixel = control.PointToScreen(target);
            KeyboardInput.BringToFront(new System.Windows.Interop.WindowInteropHelper(window).Handle);
            NativeInput.Send(NativeInput.Move(new Win32.Point { X = (int)Math.Round(pixel.X), Y = (int)Math.Round(pixel.Y) }));
            await handShown.Task.WaitAsync(RealViewTasks.Limit);
            await window.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            var pointer = Pointer();
            var hand = LoadCursor(0, StandardHand);
            if (hand == 0)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            var seen = $"pointer at {pointer.X}, {pointer.Y} (moved to {Math.Round(pixel.X)}, {Math.Round(pixel.Y)}), showing {pointer.Showing}, cursor {pointer.Cursor}, system hand {hand}.";
            Assert.True(Math.Abs(pointer.X - pixel.X) <= 2 && Math.Abs(pointer.Y - pixel.Y) <= 2, "The pointer is not over the mention: " + seen);
            Assert.True(pointer.Showing, "The pointer is hidden: " + seen);
            Assert.True(pointer.Cursor == hand, "The pointer over the mention is not the system hand: " + seen);
            Assert.False(card.IsLoaded, "Hovering opened a card although cards open on click.");
            await RealClick.OnAsync(window, control, target, RealViewTasks.Limit);
            await opened.Task.WaitAsync(RealViewTasks.Limit);
            var keyPressed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            window.PreviewKeyDown += (_, _) => keyPressed.TrySetResult();
            KeyboardInput.Chord(KeyboardInput.Control);
            await keyPressed.Task.WaitAsync(RealViewTasks.Limit);
            await window.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Assert.True(card.IsLoaded, "Pressing Ctrl closed the card. In order: " + string.Join(" > ", timeline));
        }
        finally
        {
            cursor.RemoveValueChanged(description, cursorChanged);
        }
    }

    [WpfFact]
    public async Task Starts_one_real_browser_when_it_opens_shows_each_expanded_description_in_it_and_releases_it_on_close()
    {
        using var view = new RealViewTasks();
        view.Add("First", "alphadescription");
        view.Add("Second", "betadescription");

        // The browser starts with the window, before any task is expanded.
        var core = await view.ShowAsync();
        var browser = view.Browser;
        var window = view.Window;

        view.Expand("First");
        await view.WaitForPageText(core, "alphadescription");
        view.Expand("Second");
        await view.WaitForPageText(core, "betadescription");

        var web = Assert.Single(view.WebViews);
        Assert.Same(core, ((WebView2CompositionControl)web.Element).CoreWebView2);
        Assert.Equal(browser.Id, (int)core.BrowserProcessId);

        window.Close();

        await browser.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(RealViewTasks.Limit);
    }

    [WpfFact]
    public async Task Shows_a_visible_line_and_padding_around_every_table_cell_before_anything_is_selected()
    {
        using var view = new RealViewTasks();
        view.Add("Table", "intro\n\n| a | b |\n| --- | --- |\n| 1 | 2 |\n\nendmarker");
        var core = await view.ShowAsync();
        view.Expand("Table");
        await view.WaitForPageText(core, "endmarker");

        var styles = System.Text.Json.JsonSerializer.Deserialize<string[]>(await core.ExecuteScriptAsync("""
            Array.from(document.querySelectorAll('th,td'), e => {
                const c = getComputedStyle(e);
                const widths = [c.borderTopWidth, c.borderRightWidth, c.borderBottomWidth, c.borderLeftWidth]
                    .map(width => Math.round(parseFloat(width) * devicePixelRatio) + 'px');
                return widths.concat([c.borderTopStyle, c.borderTopColor, c.paddingTop]).join(' ');
            }).concat(getComputedStyle(document.querySelector('table')).borderCollapse)
            """))!;

        const string Width = @"[1-9]\d*(\.\d+)?px";
        var cell = $@"^{Width} {Width} {Width} {Width} (solid|dotted|dashed|double|groove|ridge|inset|outset) rgb\(\d+, \d+, \d+\) {Width}$";
        Assert.True(styles.Length > 1, "The page has no table cells.");
        Assert.All(styles.SkipLast(1), style => Assert.Matches(cell, style));
        Assert.Equal("collapse", styles[^1]);
    }

    private static async Task<bool> HeightSettled(WebView2CompositionControl control, CoreWebView2 core)
    {
        using var deadline = new CancellationTokenSource(RealViewTasks.Limit);
        using var resized = new SemaphoreSlim(0);
        void OnResized(object? sender, SizeChangedEventArgs e) => resized.Release();
        control.SizeChanged += OnResized;
        try
        {
            while (Math.Abs(control.ActualHeight - (await PageHeight(core) * control.ZoomFactor)) > 1)
            {
                await resized.WaitAsync(deadline.Token);
            }
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            control.SizeChanged -= OnResized;
        }

        return true;
    }

    private static async Task<double> PageHeight(CoreWebView2 core) =>
        double.Parse(await core.ExecuteScriptAsync("document.documentElement.getBoundingClientRect().height"), System.Globalization.CultureInfo.InvariantCulture);

    private const int StandardHand = 32649;

    private static (bool Showing, nint Cursor, int X, int Y) Pointer()
    {
        var info = new CursorInfo { Size = Marshal.SizeOf<CursorInfo>() };
        if (!GetCursorInfo(ref info))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        return ((info.Flags & 1) != 0, info.Cursor, info.X, info.Y);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo
    {
        public int Size;
        public int Flags;
        public nint Cursor;
        public int X;
        public int Y;
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll", EntryPoint = "LoadCursorW", SetLastError = true)] private static extern nint LoadCursor(nint instance, nint name);
}
