using Android.Graphics;
using Android.Text;
using Android.Text.Style;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>
/// Styles one field's text from Rendering's spans: the colors of the theme's text look, bold, italic, strike-through,
/// underlined links, monospace code, larger headings, dimmed Markdown marks, and a chip over each mention. Each call replaces the spans the last one added.
/// </summary>
internal sealed class FieldStyler
{
    private readonly List<Java.Lang.Object> _applied = [];

    public void Apply(IEditable text, IReadOnlyList<StyledSpan> spans, IReadOnlyList<MentionChip> chips, TextLook look, Color textColor, float density)
    {
        foreach (var old in _applied)
        {
            text.RemoveSpan(old);
        }

        _applied.Clear();
        foreach (var span in spans)
        {
            var end = Math.Min(span.Start + span.Length, text.Length());
            if (span.Start < end)
            {
                Style(text, span, span.Start, end, look, textColor);
            }
        }

        foreach (var chip in chips)
        {
            var end = Math.Min(chip.Start + chip.Length, text.Length());
            if (chip.Start < end)
            {
                Add(text, new MentionChipSpan(chip.Text, look, density), chip.Start, end);
            }
        }
    }

    private void Style(IEditable text, StyledSpan span, int start, int end, TextLook look, Color textColor)
    {
        if ((span.Styles & SpanStyle.Marker) != 0)
        {
            Add(text, new ForegroundColorSpan(Color.Argb((int)(TextLooks.MarkerOpacity * 255), textColor.R, textColor.G, textColor.B)), start, end);
        }
        else if (look.ColorOf(span) is { } color)
        {
            Add(text, new ForegroundColorSpan(Color.ParseColor(color)), start, end);
        }

        if ((span.Styles & SpanStyle.Bold) != 0 || span.HeadingLevel > 0)
        {
            Add(text, new StyleSpan(TypefaceStyle.Bold), start, end);
        }

        if ((span.Styles & SpanStyle.Italic) != 0)
        {
            Add(text, new StyleSpan(TypefaceStyle.Italic), start, end);
        }

        if ((span.Styles & SpanStyle.Strikethrough) != 0)
        {
            Add(text, new StrikethroughSpan(), start, end);
        }

        if (span.LinkAddress is not null)
        {
            Add(text, new UnderlineSpan(), start, end);
        }

        if ((span.Styles & SpanStyle.Code) != 0)
        {
            Add(text, new TypefaceSpan("monospace"), start, end);
            var background = Color.ParseColor(look.CodeBackground);
            Add(text, new BackgroundColorSpan(Color.Argb((int)(look.CodeBackgroundOpacity * 255), background.R, background.G, background.B)), start, end);
        }

        if (span.HeadingLevel > 0)
        {
            Add(text, new RelativeSizeSpan((float)TextLooks.HeadingScale(span.HeadingLevel)), start, end);
        }
    }

    private void Add(IEditable text, Java.Lang.Object span, int start, int end)
    {
        text.SetSpan(span, start, end, SpanTypes.ExclusiveExclusive);
        _applied.Add(span);
    }
}
