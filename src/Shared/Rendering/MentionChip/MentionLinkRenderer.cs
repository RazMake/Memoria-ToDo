using System.Globalization;
using Markdig.Renderers;
using Markdig.Renderers.Html;

namespace Memoria.ToDo.Shared.Rendering.MentionChip;

/// <summary>Shows a mention as a link to its contact address, with the look and number of <see cref="MentionInlineRenderer"/>'s span, so the phone's web view can report a long press on it.</summary>
internal sealed class MentionLinkRenderer : HtmlObjectRenderer<MentionInline>
{
    protected override void Write(HtmlRenderer renderer, MentionInline mention)
    {
        if (!renderer.EnableHtmlForInline)
        {
            renderer.WriteChildren(mention);
            return;
        }

        renderer.Write("<a class=\"mention\" data-mention=\"").Write(mention.Number.ToString(CultureInfo.InvariantCulture)).Write("\" href=\"");
        renderer.WriteEscapeUrl(mention.Address);
        renderer.Write("\">");
        renderer.WriteChildren(mention);
        renderer.Write("</a>");
    }
}
