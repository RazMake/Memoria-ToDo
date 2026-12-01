using Android.Content.Res;
using Android.Graphics;
using Android.Text;
using Android.Text.Method;
using Android.Text.Style;
using Android.Views;
using Android.Widget;
using System.Runtime.CompilerServices;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskEditor;

public static class MarkdownText
{
    /// <summary>
    /// Shows a title's Markdown as styled text that can be selected for copy. A tap still reaches the view's click handler, a tap on a
    /// link calls <paramref name="openLink"/>, a tap while text is selected only clears the selection, and a long press on a mention
    /// calls <paramref name="showContact"/> with its address instead of selecting.
    /// </summary>
    public static void ShowTitle(TextView view, string markdown, Action<string> openLink, Action<string> showContact)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(openLink);
        ArgumentNullException.ThrowIfNull(showContact);
        var dark = (view.Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;
        var look = TextLooks.Of(dark);
        var density = view.Resources!.DisplayMetrics!.Density;
        var chips = Mentions.Chips(markdown, true)
            .Select(mention => new MentionChip(mention.Start, mention.Length, mention.StoredText))
            .ToList();
        var targets = new List<Target>();
        var text = TitleStyling.Of(markdown, chips, look, new Color(view.CurrentTextColor), density, (styled, spans) =>
        {
            foreach (var span in spans.Where(span => span.LinkAddress is not null && (span.Styles & SpanStyle.Marker) == 0))
            {
                var address = span.LinkAddress!;
                var link = new TitleLink(() => openLink(address));
                styled.SetSpan(link, span.Start, span.Start + span.Length, SpanTypes.ExclusiveExclusive);
                targets.Add(new Target(link, null, link));
            }

            foreach (var mention in Mentions.Chips(markdown, true))
            {
                var marker = new MentionMarker();
                styled.SetSpan(marker, mention.Start, mention.Start + mention.Length, SpanTypes.ExclusiveExclusive);
                targets.Add(new Target(marker, mention.Address, null));
            }
        });

        // The markers are gone now, so each span's range is where its target sits in the shown text. Only these ranges are used from
        // here on: Android is never asked for the span objects, which a trimmed release build doesn't map back to managed ones.
        targets.RemoveAll(target => !target.Locate(text));

        // Selectable first: it sets the movement method and makes a long press select a word. The touch listener handles links itself.
        view.SetTextIsSelectable(true);
        view.SetText(text, TextView.BufferType.Spannable);
        Touches.GetValue(view, NewTouch).Show(targets, showContact);
    }

    // One touch handler per title view, so showing a title again during a press keeps where the press started.
    private static readonly ConditionalWeakTable<TextView, TitleTouch> Touches = new();

    private static TitleTouch NewTouch(TextView view)
    {
        var touch = new TitleTouch(view);
        view.SetOnTouchListener(touch);
        view.SetOnLongClickListener(touch);
        return touch;
    }

    private sealed class TitleLink(Action open) : ClickableSpan
    {
        public override void OnClick(View widget) => open();
    }

    // Rides in the text only so Android moves its range as the markers are removed.
    private sealed class MentionMarker : Java.Lang.Object;

    // A mention (with an address) or a link (with an action) and the range it covers in the shown text.
    private sealed class Target(Java.Lang.Object span, string? address, TitleLink? link)
    {
        public string? Address { get; } = address;
        public TitleLink? Link { get; } = link;
        public int Start { get; private set; }
        public int End { get; private set; }

        // False when the span collapsed to nothing, as when only markers were inside it.
        public bool Locate(ISpanned text)
        {
            Start = text.GetSpanStart(span);
            End = text.GetSpanEnd(span);
            return Start >= 0 && End > Start;
        }
    }

    private sealed class TitleTouch(TextView view) : Java.Lang.Object, View.IOnTouchListener, View.IOnLongClickListener
    {
        private IReadOnlyList<Target> _targets = [];
        private Action<string> _showContact = _ => { };
        private Target? _pressed;
        private bool _tracking;
        private bool _clearsSelection;
        private bool _longPressed;
        private bool _isTap;
        private float _downX;
        private float _downY;

        // Replaces what the handler looks up with a newly shown title's targets. A press in progress stays on the link it started on.
        public void Show(IReadOnlyList<Target> targets, Action<string> showContact)
        {
            var pressed = _pressed;
            _targets = targets;
            _showContact = showContact;
            _pressed = pressed is null ? null : targets.FirstOrDefault(target => target.Link is not null && target.Start == pressed.Start && target.End == pressed.End);
        }

        // A long press on a mention shows its contact and returns true, which stops Android from selecting text; elsewhere it selects.
        public bool OnLongClick(View? touched)
        {
            _longPressed = true;
            if (TargetAt(_downX, _downY, true) is not { } mention)
            {
                return false;
            }

            if (view.HasSelection)
            {
                EndSelection();
            }

            _showContact(mention.Address!);
            return true;
        }

        // Down is never consumed, so the view records the touch and schedules its long press. The Up of a tap is ours: on
        // a selectable view Android spends a first tap on taking focus and posts its click for later, so we click at once instead.
        public bool OnTouch(View? touched, MotionEvent? motion)
        {
            ArgumentNullException.ThrowIfNull(motion);
            if (motion.ActionMasked == MotionEventActions.Down)
            {
                _downX = motion.GetX();
                _downY = motion.GetY();
                _longPressed = false;
                _isTap = true;
                _clearsSelection = view.HasSelection;
                _pressed = _clearsSelection ? null : TargetAt(_downX, _downY, false);
                _tracking = _pressed is not null;
                return false;
            }

            if (_clearsSelection)
            {
                return ClearSelection(motion);
            }

            if (motion.ActionMasked == MotionEventActions.Move && _isTap)
            {
                _isTap = StaysWithinTapSlop(motion.GetX(), motion.GetY());
            }

            if (!_tracking)
            {
                return ClickOnTapUp(motion);
            }

            if (motion.ActionMasked == MotionEventActions.Up)
            {
                var pressed = _pressed;
                _pressed = null;
                _tracking = false;

                // After a long press the view finishes the gesture itself; a performed long press suppresses its click.
                if (_longPressed)
                {
                    return false;
                }

                CancelView(motion);
                if (pressed is not null && pressed == TargetAt(motion.GetX(), motion.GetY(), false))
                {
                    pressed.Link!.OnClick(view);
                }

                return true;
            }

            if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _pressed = null;
                _tracking = false;
            }
            else if (motion.ActionMasked == MotionEventActions.Move && (_pressed is null || _pressed != TargetAt(motion.GetX(), motion.GetY(), false)))
            {
                _pressed = null;
            }

            return false;
        }

        // Same test as Android's View.pointInView(x, y, slop): a finger that strays further than the touch slop is no longer tapping.
        private bool StaysWithinTapSlop(float x, float y)
        {
            var slop = ViewConfiguration.Get(view.Context!)!.ScaledTouchSlop;
            return x >= -slop && y >= -slop && x < view.Width + slop && y < view.Height + slop;
        }

        // Clicks the view on the Up of a plain tap. Any other Up goes to the view, which won't click: a finger that strayed cleared its
        // pressed state, and a performed long press suppresses its click.
        private bool ClickOnTapUp(MotionEvent motion)
        {
            if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _isTap = false;
            }

            if (motion.ActionMasked != MotionEventActions.Up)
            {
                return false;
            }

            // Reset first: the click may rebind the row and call ShowTitle again.
            var isTap = _isTap && !_longPressed;
            _isTap = false;
            if (!isTap)
            {
                return false;
            }

            CancelView(motion);
            view.PerformClick();
            return true;
        }

        // Consuming an Up leaves the view without its own Up, so cancel its touch: that clears its pending long press and pressed state.
        private void CancelView(MotionEvent motion)
        {
            var cancel = MotionEvent.Obtain(motion)!;
            cancel.Action = MotionEventActions.Cancel;
            view.OnTouchEvent(cancel);
            cancel.Recycle();
        }

        // A tap while text is selected only clears the selection; the touches around it never reach the click handler.
        private bool ClearSelection(MotionEvent motion)
        {
            if (motion.ActionMasked == MotionEventActions.Up)
            {
                _clearsSelection = false;
                if (_longPressed)
                {
                    return false;
                }

                CancelView(motion);

                EndSelection();
                return true;
            }

            if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _clearsSelection = false;
            }

            return false;
        }

        // Turning selection off and on again finishes Android's selection menu and handles.
        private void EndSelection()
        {
            view.SetTextIsSelectable(false);
            view.SetTextIsSelectable(true);
        }

        // The mention (or link) under the touch point, or null: the point must lie on text, not beside a short line. A target is hit
        // when the point is between where its range starts and ends on that line, so a press anywhere on a chip counts as on its
        // mention while the plain text beside it doesn't.
        private Target? TargetAt(float touchX, float touchY, bool mention)
        {
            var layout = view.Layout;
            var x = touchX - view.TotalPaddingLeft + view.ScrollX;
            var y = touchY - view.TotalPaddingTop + view.ScrollY;
            if (layout is null || y < 0 || y >= layout.Height)
            {
                return null;
            }

            var line = layout.GetLineForVertical((int)y);
            if (x < layout.GetLineLeft(line) || x > layout.GetLineRight(line))
            {
                return null;
            }

            var lineStart = layout.GetLineStart(line);
            var lineEnd = layout.GetLineEnd(line);
            foreach (var target in _targets)
            {
                if ((target.Address is not null) != mention || target.End <= lineStart || target.Start >= lineEnd)
                {
                    continue;
                }

                var from = layout.GetPrimaryHorizontal(Math.Max(target.Start, lineStart));
                var to = target.End < lineEnd || line == layout.LineCount - 1
                    ? layout.GetPrimaryHorizontal(target.End)
                    : LineEndEdge(layout, line);
                if (x >= Math.Min(from, to) && x < Math.Max(from, to))
                {
                    return target;
                }
            }

            return null;
        }

        // Where a wrapped line's text ends. The offset at the line's end belongs to the next line, so its x is that line's start.
        private static float LineEndEdge(Layout layout, int line) =>
            layout.GetParagraphDirection(line) == TextLayoutDirection.LeftToRight ? layout.GetLineRight(line) : layout.GetLineLeft(line);
    }
}
