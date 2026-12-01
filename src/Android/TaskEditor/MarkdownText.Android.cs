using Android.Content.Res;
using Android.Graphics;
using Android.Text;
using Android.Text.Method;
using Android.Text.Style;
using Android.Views;
using Android.Widget;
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
        var text = TitleStyling.Of(markdown, chips, look, new Color(view.CurrentTextColor), density, (styled, spans) =>
        {
            foreach (var span in spans.Where(span => span.LinkAddress is not null && (span.Styles & SpanStyle.Marker) == 0))
            {
                var address = span.LinkAddress!;
                styled.SetSpan(new TitleLink(() => openLink(address)), span.Start, span.Start + span.Length, SpanTypes.ExclusiveExclusive);
            }

            foreach (var mention in Mentions.Chips(markdown, true))
            {
                styled.SetSpan(new MentionAddress(mention.Address), mention.Start, mention.Start + mention.Length, SpanTypes.ExclusiveExclusive);
            }
        });

        // Selectable first: it sets the movement method and makes a long press select a word. The touch listener handles links itself.
        view.SetTextIsSelectable(true);
        view.SetText(text, TextView.BufferType.Spannable);
        var touch = new TitleTouch(view, showContact);
        view.SetOnTouchListener(touch);
        view.SetOnLongClickListener(touch);
    }

    private sealed class TitleLink(Action open) : ClickableSpan
    {
        public override void OnClick(View widget) => open();
    }

    private sealed class MentionAddress(string address) : Java.Lang.Object
    {
        public string Address { get; } = address;
    }

    private sealed class TitleTouch(TextView view, Action<string> showContact) : Java.Lang.Object, View.IOnTouchListener, View.IOnLongClickListener
    {
        private ClickableSpan? _pressed;
        private bool _tracking;
        private bool _clearsSelection;
        private bool _longPressed;
        private float _downX;
        private float _downY;

        // A long press on a mention shows its contact and returns true, which stops Android from selecting text; elsewhere it selects.
        public bool OnLongClick(View? touched)
        {
            _longPressed = true;
            if (SpanAt<MentionAddress>(_downX, _downY) is not { } mention)
            {
                return false;
            }

            showContact(mention.Address);
            return true;
        }

        // Down is never consumed, so the view records the touch and schedules its long press. Only the Up of a tap on a link is ours.
        public bool OnTouch(View? touched, MotionEvent? motion)
        {
            ArgumentNullException.ThrowIfNull(motion);
            if (motion.ActionMasked == MotionEventActions.Down)
            {
                _downX = motion.GetX();
                _downY = motion.GetY();
                _longPressed = false;
                _clearsSelection = view.HasSelection;
                _pressed = _clearsSelection ? null : SpanAt<ClickableSpan>(_downX, _downY);
                _tracking = _pressed is not null;
                return false;
            }

            if (_clearsSelection)
            {
                return ClearSelection(motion);
            }

            if (!_tracking)
            {
                return false;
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
                if (pressed is not null && pressed.Equals(SpanAt<ClickableSpan>(motion.GetX(), motion.GetY())))
                {
                    pressed.OnClick(view);
                }

                return true;
            }

            if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _pressed = null;
                _tracking = false;
            }
            else if (motion.ActionMasked == MotionEventActions.Move && _pressed?.Equals(SpanAt<ClickableSpan>(motion.GetX(), motion.GetY())) != true)
            {
                _pressed = null;
            }

            return false;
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

                // Turning selection off and on again is what finishes Android's selection menu and handles.
                view.SetTextIsSelectable(false);
                view.SetTextIsSelectable(true);
                return true;
            }

            if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _clearsSelection = false;
            }

            return false;
        }

        // The span of type T under the touch point, or null: the point must lie on text, not beside a short line.
        private T? SpanAt<T>(float touchX, float touchY) where T : class
        {
            var layout = view.Layout;
            var x = touchX - view.TotalPaddingLeft + view.ScrollX;
            var y = touchY - view.TotalPaddingTop + view.ScrollY;
            if (layout is null || y < 0 || y >= layout.Height || view.TextFormatted is not ISpanned text)
            {
                return null;
            }

            var line = layout.GetLineForVertical((int)y);
            if (x < layout.GetLineLeft(line) || x > layout.GetLineRight(line))
            {
                return null;
            }

            var offset = layout.GetOffsetForHorizontal(line, x);
            return text.GetSpans(offset, offset, Java.Lang.Class.FromType(typeof(T)))?.OfType<T>().FirstOrDefault();
        }
    }
}
