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
    public static void ShowTitle(TextView view, string markdown, Action<string> openLink)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(markdown);
        ArgumentNullException.ThrowIfNull(openLink);
        var dark = (view.Resources!.Configuration!.UiMode & UiMode.NightMask) == UiMode.NightYes;
        var look = TextLooks.Of(dark);
        var density = view.Resources!.DisplayMetrics!.Density;
        var chips = Mentions.Chips(markdown, true)
            .Select(mention => new MentionChip(mention.Start, mention.Length, mention.StoredText))
            .ToList();
        var text = TitleStyling.Of(markdown, chips, look, new Color(view.CurrentTextColor), density,         (styled, spans) =>
        {
            foreach (var span in spans.Where(span => span.LinkAddress is not null && (span.Styles & SpanStyle.Marker) == 0))
            {
                var address = span.LinkAddress!;
                styled.SetSpan(new TitleLink(() => openLink(address)), span.Start, span.Start + span.Length, SpanTypes.ExclusiveExclusive);
            }
        });

        view.SetText(text, TextView.BufferType.Spannable);
        view.MovementMethod = LinkMovementMethod.Instance;
        view.SetOnTouchListener(new LinkTouch(view, text));
    }

    private sealed class TitleLink(Action open) : ClickableSpan
    {
        public override void OnClick(View widget) => open();
    }

    private sealed class LinkTouch(TextView view, SpannableStringBuilder text) : Java.Lang.Object, View.IOnTouchListener
    {
        private ClickableSpan? _pressed;
        private bool _tracking;

        public bool OnTouch(View? touched, MotionEvent? motion)
        {
            ArgumentNullException.ThrowIfNull(motion);
            if (motion.ActionMasked == MotionEventActions.Down)
            {
                _pressed = LinkAt(motion);
                _tracking = _pressed is not null;
                return _tracking;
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
                if (pressed is not null && pressed.Equals(LinkAt(motion)))
                {
                    pressed.OnClick(view);
                }
            }
            else if (motion.ActionMasked == MotionEventActions.Cancel)
            {
                _pressed = null;
                _tracking = false;
            }
            else if (motion.ActionMasked == MotionEventActions.Move && _pressed?.Equals(LinkAt(motion)) != true)
            {
                _pressed = null;
            }

            return true;
        }

        private ClickableSpan? LinkAt(MotionEvent motion)
        {
            var layout = view.Layout;
            var x = motion.GetX() - view.TotalPaddingLeft + view.ScrollX;
            var y = motion.GetY() - view.TotalPaddingTop + view.ScrollY;
            if (layout is null || y < 0 || y >= layout.Height)
            {
                return null;
            }

            var line = layout.GetLineForVertical((int)y);
            if (x < layout.GetLineLeft(line) || x > layout.GetLineRight(line))
            {
                return null;
            }

            var offset = layout.GetOffsetForHorizontal(line, x);
            return text.GetSpans(offset, offset, Java.Lang.Class.FromType(typeof(ClickableSpan)))?.OfType<ClickableSpan>().FirstOrDefault();
        }
    }
}
