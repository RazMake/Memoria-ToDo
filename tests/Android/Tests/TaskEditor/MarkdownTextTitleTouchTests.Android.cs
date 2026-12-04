using Android.App;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Widget;
using Memoria.ToDo.Testing;
using Xunit;

namespace Memoria.ToDo.Android.TaskEditor.Tests;

/// <summary>
/// What a finger on a title shown by <see cref="MarkdownText.ShowTitle"/> does: a long press on a mention shows its contact, a tap on a
/// link opens it, and the plain text beside either does neither. The title has a fixed size and is laid out but never put in a window, and
/// the touches are dispatched to it directly, so no app or activity starts. A touch's place is worked out from the view's public layout.
/// Runs only in the Android test app.
/// </summary>
[Integration]
public sealed class MarkdownText_title_touches
{
    private const string Ana = "[Ana Pop](contact:anap \"{fullName}\")";
    private const string Bob = "[Bob Ionescu](contact:bob \"{fullName}\")";
    private const string Docs = "[the docs](https://example.com/docs)";
    private const string WrappingLinkLabel = "alpha bravo charlie delta echo foxtrot";
    private const string WrappingLink = $"[{WrappingLinkLabel}](https://example.com/wrap)";

    private readonly List<string> _opened = [];
    private readonly List<string> _contacts = [];

    // Android views are made, shown, and touched on the main thread, where they belong.
    private static Task OnMainThread(Action body) => MainThread.InvokeOnMainThreadAsync(body);

    // A detached parent supplies context-menu routing and layout parameters without opening a screen.
    private static TextView NewTitle()
    {
        var parent = new FrameLayout(Application.Context);
        var view = new TextView(Application.Context);
        parent.AddView(view, new FrameLayout.LayoutParams(
            ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent));
        return view;
    }

    // Lays the view out at a fixed width: the width its text takes on one line, times the fraction. Under 1 the text wraps.
    private static void LayOut(TextView view, double fraction)
    {
        var width = (int)Math.Ceiling(view.Paint!.MeasureText(view.Text) * fraction);
        view.Measure(
            View.MeasureSpec.MakeMeasureSpec(width, MeasureSpecMode.Exactly),
            View.MeasureSpec.MakeMeasureSpec(0, MeasureSpecMode.Unspecified));
        view.Layout(0, 0, view.MeasuredWidth, view.MeasuredHeight);
    }

    private TextView Show(string markdown, double fraction = 2)
    {
        var view = NewTitle();
        ShowAgain(view, markdown, _opened.Add, _contacts.Add, fraction);
        return view;
    }

    private static void ShowAgain(TextView view, string markdown, Action<string> openLink, Action<string> showContact, double fraction = 2)
    {
        MarkdownText.ShowTitle(view, markdown, openLink, showContact);
        LayOut(view, fraction);
    }

    // Where the text from one offset to another sits on a line, in the view's own coordinates.
    private static (float From, float To) Span(TextView view, int from, int to) =>
        (view.Layout!.GetPrimaryHorizontal(from) + view.TotalPaddingLeft - view.ScrollX,
         view.Layout!.GetPrimaryHorizontal(to) + view.TotalPaddingLeft - view.ScrollX);

    private static float LineMiddle(TextView view, int line) =>
        (view.Layout!.GetLineTop(line) + view.Layout!.GetLineBottom(line)) / 2f + view.TotalPaddingTop - view.ScrollY;

    private static (int Start, int End) Find(TextView view, string label)
    {
        var start = view.Text!.IndexOf(label, StringComparison.Ordinal);
        Assert.True(start >= 0, $"The view shows \"{label}\".");
        return (start, start + label.Length);
    }

    private static void Dispatch(TextView view, MotionEventActions action, float x, float y)
    {
        var time = SystemClock.UptimeMillis();
        using var motion = MotionEvent.Obtain(time, time, action, x, y, 0);
        view.DispatchTouchEvent(motion);
    }

    private static void Tap(TextView view, float x, float y)
    {
        Dispatch(view, MotionEventActions.Down, x, y);
        Dispatch(view, MotionEventActions.Up, x, y);
    }

    // The press the view's own timer would turn into a long press, held and then lifted, without waiting for the timer.
    private static void LongPress(TextView view, float x, float y)
    {
        Dispatch(view, MotionEventActions.Down, x, y);
        view.PerformLongClick();
        Dispatch(view, MotionEventActions.Up, x, y);
    }

    // ---- A long press on a mention's chip ----

    [Fact]
    public async Task a_long_press_on_the_start_of_a_mentions_chip_shows_its_contact_once_and_selects_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var (start, end) = Find(view, "Ana Pop");
            var (from, _) = Span(view, start, end);

            LongPress(view, from + 1, LineMiddle(view, 0));

            Assert.Equal(["contact:anap"], _contacts);
            Assert.False(view.HasSelection, "No word gets selected.");
        });
    }

    [Fact]
    public async Task a_long_press_on_the_middle_of_a_mentions_chip_shows_its_contact_once_and_selects_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var (start, end) = Find(view, "Ana Pop");
            var (from, to) = Span(view, start, end);

            LongPress(view, (from + to) / 2, LineMiddle(view, 0));

            Assert.Equal(["contact:anap"], _contacts);
            Assert.False(view.HasSelection, "No word gets selected.");
        });
    }

    [Fact]
    public async Task a_long_press_on_the_end_of_a_mentions_chip_shows_its_contact_once_and_selects_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var (start, end) = Find(view, "Ana Pop");
            var (_, to) = Span(view, start, end);

            LongPress(view, to - 1, LineMiddle(view, 0));

            Assert.Equal(["contact:anap"], _contacts);
            Assert.False(view.HasSelection, "No word gets selected.");
        });
    }

    [Theory]
    [InlineData("Talk")]
    [InlineData("Ana Pop")]
    public async Task holding_a_mention_ends_an_existing_selection_before_requesting_its_contact(string selectedText)
    {
        await OnMainThread(() =>
        {
            var selectedAtContact = new List<bool>();
            var clicks = 0;
            var view = NewTitle();
            ShowAgain(view, $"Talk to {Ana} now", _opened.Add, address =>
            {
                _contacts.Add(address);
                selectedAtContact.Add(view.HasSelection);
            });
            view.Click += (_, _) => clicks++;
            var (start, end) = Find(view, "Ana Pop");
            var (from, to) = Span(view, start, end);
            var x = (from + to) / 2;
            var y = LineMiddle(view, 0);

            Dispatch(view, MotionEventActions.Down, x, y);
            var (selectionStart, selectionEnd) = Find(view, selectedText);
            var text = view.TextFormatted!.JavaCast<global::Android.Text.ISpannable>();
            global::Android.Text.Selection.SetSelection(text, selectionStart, selectionEnd);
            Assert.True(view.HasSelection, "Text is selected when the hold becomes a long press.");

            Assert.True(view.PerformLongClick());
            Dispatch(view, MotionEventActions.Up, x, y);

            Assert.Equal(["contact:anap"], _contacts);
            Assert.Equal([false], selectedAtContact);
            Assert.False(view.HasSelection, "Nothing is selected after the finger lifts.");
            Assert.True(view.IsTextSelectable, "Later long presses can still select ordinary words.");
            Assert.Equal(0, clicks);
            Assert.Empty(_opened);
        });
    }

    // ---- A long press beside a mention, or where there is none ----

    [Fact]
    public async Task a_long_press_on_plain_text_right_after_a_chip_shows_no_contact()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var (start, end) = Find(view, "Ana Pop");
            var (_, to) = Span(view, start, end);

            LongPress(view, to + 1, LineMiddle(view, 0));

            Assert.Empty(_contacts);
        });
    }

    [Fact]
    public async Task a_long_press_on_plain_text_right_before_a_chip_shows_no_contact()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var (start, end) = Find(view, "Ana Pop");
            var (from, _) = Span(view, start, end);

            LongPress(view, from - 1, LineMiddle(view, 0));

            Assert.Empty(_contacts);
        });
    }

    [Fact]
    public async Task a_long_press_on_a_title_with_no_mention_shows_no_contact()
    {
        await OnMainThread(() =>
        {
            var view = Show("Talk to Ana now");
            var (start, end) = Find(view, "Ana");
            var (from, to) = Span(view, start, end);

            LongPress(view, (from + to) / 2, LineMiddle(view, 0));

            Assert.Empty(_contacts);
        });
    }

    // ---- A tap on a link ----

    [Fact]
    public async Task a_tap_on_a_link_opens_its_address()
    {
        await OnMainThread(() =>
        {
            var view = Show($"See {Docs} here");
            var (start, end) = Find(view, "the docs");
            var (from, to) = Span(view, start, end);

            Tap(view, (from + to) / 2, LineMiddle(view, 0));

            Assert.Equal(["https://example.com/docs"], _opened);
        });
    }

    [Fact]
    public async Task a_tap_on_plain_text_right_after_a_link_opens_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"See {Docs} here");
            var (start, end) = Find(view, "the docs");
            var (_, to) = Span(view, start, end);

            Tap(view, to + 1, LineMiddle(view, 0));

            Assert.Empty(_opened);
        });
    }

    [Fact]
    public async Task a_tap_on_plain_text_right_before_a_link_opens_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"See {Docs} here");
            var (start, end) = Find(view, "the docs");
            var (from, _) = Span(view, start, end);

            Tap(view, from - 1, LineMiddle(view, 0));

            Assert.Empty(_opened);
        });
    }

    // ---- A link that wraps across two lines ----

    [Fact]
    public async Task a_tap_on_the_first_line_part_of_a_wrapped_link_opens_it()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Go {WrappingLink} now", 0.6);
            var (start, end) = Find(view, WrappingLinkLabel);
            Assert.NotEqual(view.Layout!.GetLineForOffset(start), view.Layout!.GetLineForOffset(end - 1));
            var (from, _) = Span(view, start, start);

            Tap(view, from + 1, LineMiddle(view, view.Layout!.GetLineForOffset(start)));

            Assert.Equal(["https://example.com/wrap"], _opened);
        });
    }

    [Fact]
    public async Task a_tap_on_the_second_line_part_of_a_wrapped_link_opens_it()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Go {WrappingLink} now", 0.6);
            var (start, end) = Find(view, WrappingLinkLabel);
            var secondLine = view.Layout!.GetLineForOffset(start) + 1;
            Assert.Equal(secondLine, view.Layout!.GetLineForOffset(end - 1));
            var (from, _) = Span(view, view.Layout!.GetLineStart(secondLine), view.Layout!.GetLineStart(secondLine));

            Tap(view, from + 1, LineMiddle(view, secondLine));

            Assert.Equal(["https://example.com/wrap"], _opened);
        });
    }

    [Fact]
    public async Task a_tap_at_the_start_of_the_first_line_left_of_a_wrapped_link_opens_nothing()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Go {WrappingLink} now", 0.6);
            var (start, _) = Find(view, WrappingLinkLabel);
            Assert.Equal(0, view.Layout!.GetLineForOffset(start));

            Tap(view, view.TotalPaddingLeft + 1, LineMiddle(view, 0));

            Assert.Empty(_opened);
        });
    }

    // ---- A title shown again ----

    [Fact]
    public async Task showing_the_title_again_during_a_press_on_a_link_still_opens_it_with_the_new_callback_on_lifting()
    {
        await OnMainThread(() =>
        {
            var view = Show($"See {Docs} here");
            var (start, end) = Find(view, "the docs");
            var (from, to) = Span(view, start, end);
            var x = (from + to) / 2;
            var y = LineMiddle(view, 0);
            var openedByNew = new List<string>();

            Dispatch(view, MotionEventActions.Down, x, y);
            ShowAgain(view, $"See {Docs} here", openedByNew.Add, _ => { });
            Dispatch(view, MotionEventActions.Up, x, y);

            Assert.Equal(["https://example.com/docs"], openedByNew);
            Assert.Empty(_opened);
        });
    }

    [Fact]
    public async Task a_long_press_on_a_mention_after_showing_another_title_shows_the_new_contact_to_the_newest_callback_only()
    {
        await OnMainThread(() =>
        {
            var view = Show($"Talk to {Ana} now");
            var contactsOfNew = new List<string>();
            ShowAgain(view, $"Ask {Bob} too", _ => { }, contactsOfNew.Add);
            var (start, end) = Find(view, "Bob Ionescu");
            var (from, to) = Span(view, start, end);

            LongPress(view, (from + to) / 2, LineMiddle(view, 0));

            Assert.Equal(["contact:bob"], contactsOfNew);
            Assert.Empty(_contacts);
        });
    }
}
