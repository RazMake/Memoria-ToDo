using Android.Graphics;
using Android.Text;
using Android.Text.Style;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// Draws a mention as a chip: the contact's text on Rendering's mention background, in place of the characters the span covers.
/// The field's text stays the mention's Markdown.
/// </summary>
internal sealed class MentionChipSpan : ReplacementSpan
{
    private readonly string _markdown;
    private readonly TextLook _look;
    private readonly float _density;
    private readonly Paint _background = new(PaintFlags.AntiAlias);
    private readonly float _sides;
    private readonly float _top;
    private readonly float _bottom;
    private readonly float _radius;
    private StaticLayout? _layout;
    private int _layoutColor;
    private float _layoutSize;

    public MentionChipSpan(string text, TextLook look, float density)
    {
        _markdown = text;
        _look = look;
        _density = density;
        _background.Color = Color.ParseColor(look.MentionBackground);
        _sides = (float)TextLooks.MentionPaddingSides * density;
        _top = (float)TextLooks.MentionPaddingTop * density;
        _bottom = (float)TextLooks.MentionPaddingBottom * density;
        _radius = (float)TextLooks.MentionCornerRadius * density;
    }

    public override int GetSize(Paint paint, Java.Lang.ICharSequence? text, int start, int end, Paint.FontMetricsInt? fm) =>
        (int)Math.Ceiling(LayoutFor(paint).Width + 2 * _sides);

    public override void Draw(Canvas canvas, Java.Lang.ICharSequence? text, int start, int end, float x, int top, int y, int bottom, Paint paint)
    {
        var layout = LayoutFor(paint);
        canvas.DrawRoundRect(new RectF(x, y + paint.Ascent() - _top, x + layout.Width + 2 * _sides, y + paint.Descent() + _bottom), _radius, _radius, _background);
        canvas.Save();
        canvas.Translate(x + _sides, y - layout.GetLineBaseline(0));
        layout.Draw(canvas);
        canvas.Restore();
    }

    // The chip's Markdown as styled text on one line, measured and drawn with the surrounding text's paint.
    private StaticLayout LayoutFor(Paint paint)
    {
        if (_layout is null || _layoutColor != paint.Color || _layoutSize != paint.TextSize)
        {
            var styled = TitleStyling.Of(_markdown, [], _look, new Color(paint.Color), _density);
            var textPaint = new TextPaint(paint);
            var width = (int)Math.Ceiling(Layout.GetDesiredWidth(styled, 0, styled.Length(), textPaint));
            _layout = StaticLayout.Builder.Obtain(styled, 0, styled.Length(), textPaint, Math.Max(width, 1))!
                .SetIncludePad(false)!
                .SetMaxLines(1)!
                .Build();
            _layoutColor = paint.Color;
            _layoutSize = paint.TextSize;
        }

        return _layout;
    }
}

