using Android.Graphics;
using Android.Text;
using Memoria.ToDo.Shared.Rendering;

namespace Memoria.ToDo.Android.TaskEditor;

/// <summary>Turns a title-style Markdown string into styled text with its markers removed, the way the title and a chip's text show.</summary>
internal static class TitleStyling
{
    /// <summary>
    /// The styled text of the Markdown. <paramref name="chips"/> are drawn as chips, in the Markdown's offsets;
    /// <paramref name="beforeMarkersGo"/>, when given, adds more spans while those offsets still hold.
    /// </summary>
    public static SpannableStringBuilder Of(
        string markdown,
        IReadOnlyList<MentionChip> chips,
        TextLook look,
        Color textColor,
        float density,
        Action<SpannableStringBuilder, IReadOnlyList<StyledSpan>>? beforeMarkersGo = null)
    {
        var spans = StyledSpans.Of(markdown, MarkdownField.Title);
        var text = new SpannableStringBuilder(markdown);
        new FieldStyler().Apply(text, spans, chips, look, textColor, density);
        beforeMarkersGo?.Invoke(text, spans);
        foreach (var span in spans.Reverse().Where(span => (span.Styles & SpanStyle.Marker) != 0))
        {
            text.Delete(span.Start, span.Start + span.Length);
        }

        return text;
    }
}
