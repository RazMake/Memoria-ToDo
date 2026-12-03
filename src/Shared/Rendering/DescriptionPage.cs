using System.Globalization;
using System.Text;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Renderers.Html.Inlines;
using Memoria.ToDo.Shared.Rendering.ColorDirective;
using Memoria.ToDo.Shared.Rendering.ImageBox;
using Memoria.ToDo.Shared.Rendering.MentionChip;

namespace Memoria.ToDo.Shared.Rendering;

public static class DescriptionPage
{
    // Text colors for the theme; the page sets no background so the window shows through.
    private const string LightText = "#1f1f1f";
    private const string DarkText = "#f3f3f3";

    // Each theme's style block never changes, so it's built once.
    private static readonly string LightStyle = StyleOf(TextLooks.Light, LightText, false);
    private static readonly string DarkStyle = StyleOf(TextLooks.Dark, DarkText, false);
    private static readonly string LightResizableStyle = StyleOf(TextLooks.Light, LightText, true);
    private static readonly string DarkResizableStyle = StyleOf(TextLooks.Dark, DarkText, true);

    private const string ResizeRule = "resize:horizontal;";

    private static string StyleOf(TextLook look, string text, bool resizable)
    {
        var faded = look.CodeBackground + ((int)Math.Round(look.CodeBackgroundOpacity * 255)).ToString("x2", CultureInfo.InvariantCulture);
        var sizes = new StringBuilder();
        for (var level = 1; level <= 6; level++)
        {
            sizes.Append($"h{level}{{font-size:{TextLooks.HeadingScale(level).ToString(CultureInfo.InvariantCulture)}em;color:{look.HeadingColor(level)}}}");
        }

        return $"html,body{{color:{text};font-family:system-ui;font-size:14px}}"
            + sizes
            + $"a{{color:{look.Link}}}em{{color:{look.Italic}}}"
            + $".mention{{color:{text};background:{look.MentionBackground};border-radius:{TextLooks.MentionCornerRadius}px;padding:{TextLooks.MentionPaddingTop}px {TextLooks.MentionPaddingSides}px {TextLooks.MentionPaddingBottom}px;text-decoration:none}}"
            + $"code,pre{{color:{look.Code};background:{faded};font-family:{TextLooks.CodeFont},monospace}}"
            + "pre{padding:8px;overflow-x:auto}pre code{background:transparent}"
            + "table{border-collapse:collapse;margin:1em 0}th,td{border:1px solid #808080;padding:4px 8px}"
            + "[data-image]{display:inline-block;" + (resizable ? ResizeRule : "") + "overflow:hidden;max-width:100%}"
            + "[data-image] img{display:block;width:100%}";
    }

    /// <summary>
    /// The same page as <see cref="Of"/>, plus a resize corner on every loaded image box, so the user can drag an image to a new width.
    /// Throws ArgumentException when cloneAddress isn't an absolute http or https address ending in "/".
    /// </summary>
    public static string WithResizableImages(string markdown, bool dark, Uri cloneAddress) =>
        Build(markdown, dark, cloneAddress, true, new MentionInlineRenderer());

    /// <summary>
    /// The same page as <see cref="Of"/>, except that each mention is a link to its contact address, with the mention's look and number,
    /// so the phone's web view can report a long press on it. Throws as <see cref="Of"/> does.
    /// </summary>
    public static string WithMentionLinks(string markdown, bool dark, Uri cloneAddress) =>
        Build(markdown, dark, cloneAddress, false, new MentionLinkRenderer());

    /// <summary>
    /// A full HTML page of the description for the web view, in the light or dark theme.
    /// It holds no script and no raw HTML from the task, and loads images only from cloneAddress:
    /// a relative image path, such as images/&lt;task-id&gt;/&lt;image-id&gt;.png, loads from it.
    /// Throws ArgumentException when cloneAddress isn't an absolute http or https address ending in "/".
    /// </summary>
    public static string Of(string markdown, bool dark, Uri cloneAddress) => Build(markdown, dark, cloneAddress, false, new MentionInlineRenderer());

    private static string Build(string markdown, bool dark, Uri cloneAddress, bool resizable, HtmlObjectRenderer<MentionInline> mentionRenderer)
    {
        ArgumentNullException.ThrowIfNull(markdown);
        CloneAddress.Check(cloneAddress);
        var document = Markdown.Parse(markdown, DescriptionMarkdown.Pipeline);
        MentionInlines.Wrap(document);
        ImageBoxes.Box(document, markdown);
        CloneImages.Restrict(document, cloneAddress);
        NestedTextColors.Apply(document, TextLooks.Of(dark));

        var writer = new StringWriter();
        writer.Write("<!DOCTYPE html>\n<html><head><meta charset=\"utf-8\">\n");
        CloneAddress.WritePolicy(writer, cloneAddress);
        writer.Write("\n<style>");
        writer.Write(dark ? (resizable ? DarkResizableStyle : DarkStyle) : (resizable ? LightResizableStyle : LightStyle));
        writer.Write("</style>\n</head><body>\n");

        var renderer = new HtmlRenderer(writer);
        DescriptionMarkdown.Pipeline.Setup(renderer);
        renderer.ObjectRenderers.Insert(0, new ColorInlineRenderer(dark));
        renderer.ObjectRenderers.Insert(0, new ImageBoxRenderer());
        renderer.ObjectRenderers.Insert(0, mentionRenderer);
        renderer.ObjectRenderers.FindExact<LineBreakInlineRenderer>()!.RenderAsHardlineBreak = true;
        renderer.Render(document);

        writer.Write("</body></html>\n");
        return writer.ToString();
    }
}
